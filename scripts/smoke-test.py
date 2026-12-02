"""Teste HTTP isolado: SQLite nova e SMTP simulado apenas em loopback. Não usa credenciais reais."""
import html
import argparse
import base64
import hashlib
import hmac
import http.cookiejar
import json
import os
from pathlib import Path
import re
import secrets
import socket
import socketserver
import struct
import sqlite3
import subprocess
import threading
import time
import urllib.error
import urllib.parse
import urllib.request
import zlib

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--upgrade-from", type=Path, help="Copiar uma SQLite antiga para testar a migração sem tocar na origem.")
parser.add_argument("--schema-only", action="store_true", help="Verificar apenas arranque, ligações e preservação do conteúdo existente.")
parser.add_argument("--images-only", action="store_true", help="Verificar processamento HTTP e assinatura de miniaturas com dados sintéticos.")
parser.add_argument("--configuration", choices=("Debug", "Release"), default="Debug")
parser.add_argument("--published", type=Path, help="Testar uma publicação local em Production com configuração/dados sintéticos.")
args = parser.parse_args()
APP = args.published.resolve() if args.published else ROOT / "src/ProjectEnergy.Web"
RUN = ROOT / "artifacts" / ("smoke-" + time.strftime("%Y%m%d-%H%M%S"))
RUN.mkdir(parents=True)
results = []
image_fixture = None
def content_snapshot(path):
    with sqlite3.connect(path) as db:
        return {table: db.execute(f'SELECT * FROM "{table}" ORDER BY rowid').fetchall()
                for table in ("umbracoContentVersion", "umbracoDocumentVersion", "umbracoPropertyData")}

if args.upgrade_from:
    with sqlite3.connect(args.upgrade_from.resolve().as_uri() + "?mode=ro", uri=True) as source:
        with sqlite3.connect(RUN / "test.sqlite.db") as destination:
            source.backup(destination)
    previous_content = content_snapshot(RUN / "test.sqlite.db")

class SmtpHandler(socketserver.StreamRequestHandler):
    messages = 0
    def handle(self):
        self.wfile.write(b"220 local test SMTP\r\n")
        data = False
        while line := self.rfile.readline():
            if data:
                if line == b".\r\n":
                    type(self).messages += 1
                    data = False
                    self.wfile.write(b"250 accepted\r\n")
                continue
            command = line.split(b" ")[0].strip().upper()
            if command in (b"EHLO", b"HELO"):
                self.wfile.write(b"250 localhost\r\n")
            elif command == b"DATA":
                data = True
                self.wfile.write(b"354 send data\r\n")
            elif command == b"QUIT":
                self.wfile.write(b"221 bye\r\n")
                break
            else:
                self.wfile.write(b"250 OK\r\n")

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args): return None

smtp = socketserver.ThreadingTCPServer(("127.0.0.1", 0), SmtpHandler)
threading.Thread(target=smtp.serve_forever, daemon=True).start()
with socket.socket() as sock:
    sock.bind(("127.0.0.1", 0))
    port = sock.getsockname()[1]
base = f"http://localhost:{port}"
env = os.environ.copy()
env.update({
    "ASPNETCORE_ENVIRONMENT": "Production" if args.published else "Development",
    "ASPNETCORE_URLS": f"http://127.0.0.1:{port}",
    "ConnectionStrings__umbracoDbDSN": f"Data Source={RUN / 'test.sqlite.db'};Foreign Keys=True",
    "ConnectionStrings__umbracoDbDSN_ProviderName": "Microsoft.Data.Sqlite",
    "Umbraco__CMS__Unattended__InstallUnattended": "true",
    "Umbraco__CMS__Unattended__UnattendedUserName": "Smoke Test",
    "Umbraco__CMS__Unattended__UnattendedUserEmail": "smoke@example.test",
    "Umbraco__CMS__Unattended__UnattendedUserPassword": secrets.token_urlsafe(30) + "Aa1!",
    "Umbraco__CMS__Imaging__HMACSecretKey": base64.b64encode(secrets.token_bytes(64)).decode(),
    "Site__PreviewEnabled": "false", "Site__AllowIndexing": "false", "Site__SeedDemoContent": "true",
    "Site__PublicBaseUrl": "https://preview.example.test",
    "Contact__Enabled": "true", "Contact__PrivacyApproved": "true",
    "Contact__PrivacyPolicyUrl": "", "Contact__PrivacyPolicyUrls__pt": "/pt/privacidade/",
    "Contact__PrivacyPolicyUrls__en": "/en/privacy/", "Contact__Recipient": "team@example.test",
    "Contact__Smtp__Host": "127.0.0.1", "Contact__Smtp__Port": str(smtp.server_address[1]),
    "Contact__Smtp__UseTls": "false", "Contact__Smtp__From": "website@example.test",
    "Contact__Smtp__Username": "", "Contact__Smtp__Password": "",
})
# Não herdar configuração de uma instalação real.
env.pop("PROJECTENERGY_CONFIG", None)
cookies = http.cookiejar.CookieJar()
client = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(cookies), NoRedirect())

def request(path, data=None, headers=None):
    req = urllib.request.Request(base + path, data=data, headers=headers or {})
    try:
        response = client.open(req, timeout=20)
    except urllib.error.HTTPError as error:
        response = error
    return response.code, response.read().decode("utf-8", errors="replace"), response.headers

def request_bytes(path):
    try:
        response = client.open(urllib.request.Request(base + path), timeout=20)
    except urllib.error.HTTPError as error:
        response = error
    return response.code, response.read(), response.headers

def verify_images():
    global image_fixture
    fixture = APP / "wwwroot/media" / ("image-smoke-" + secrets.token_hex(8))
    fixture.mkdir(parents=True)
    image_fixture = fixture
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xffffffff)
    pixels = b"".join(b"\0" + bytes((y * 4, y * 6, 100, 255)) * 64 for y in range(40))
    image = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", 64, 40, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(pixels)) + chunk(b"IEND", b"")
    (fixture / "source.png").write_bytes(image)
    path = "/media/" + fixture.name + "/source.png"
    key = base64.b64decode(env["Umbraco__CMS__Imaging__HMACSecretKey"])
    def signed(query):
        url = path + "?" + query
        return url + "&hmac=" + hmac.new(key, url.lower().encode("ascii"), hashlib.sha256).hexdigest()
    def png_size(data):
        return struct.unpack(">II", data[16:24]) if data.startswith(b"\x89PNG\r\n\x1a\n") else None
    status, data, _ = request_bytes(path)
    check("Imagem original servida", status == 200 and png_size(data) == (64, 40))
    resized = signed("width=16")
    status, data, headers = request_bytes(resized)
    check("Miniatura PNG assinada e redimensionada", status == 200 and png_size(data) == (16, 10))
    check("Cache devolve a mesma miniatura", request_bytes(resized)[1] == data)
    status, data, _ = request_bytes(signed("width=16&height=16&rmode=crop"))
    check("Recorte quadrado via middleware", status == 200 and png_size(data) == (16, 16))
    status, data, headers = request_bytes(signed("width=16&format=webp"))
    check("Conversão HTTP para WebP", status == 200 and data.startswith(b"RIFF") and data[8:12] == b"WEBP" and "image/webp" in headers.get("Content-Type", ""))
    status, data, headers = request_bytes(signed("width=16&format=jpg"))
    check("Conversão HTTP para JPEG", status == 200 and data.startswith(b"\xff\xd8") and "image/jpeg" in headers.get("Content-Type", ""))
    check("Dimensões adulteradas invalidam assinatura", request_bytes(resized.replace("width=16", "width=20"))[0] != 200)
    check("Transformação sem assinatura recusada", request_bytes(path + "?width=16")[0] != 200)
    status, shell, _ = request("/umbraco/")
    check("Backoffice local carrega", status == 200 and "umbraco" in shell.lower())
    check("Backoffice continua oculto externamente", request("/umbraco/", headers={"Host": "preview.example.test", "Cf-Ray": "image-test"})[0] == 404)
    check("Aplicação saudável após processar imagens", request("/health/ready")[0] == 200)

def check(name, condition):
    results.append({"check": name, "passed": bool(condition)})
    print(("PASS " if condition else "FAIL ") + name, flush=True)
    if not condition: raise AssertionError(name)

with (RUN / "server.log").open("w", encoding="utf-8") as log:
    assembly = APP / "ProjectEnergy.Web.dll" if args.published else APP / f"bin/{args.configuration}/net10.0/ProjectEnergy.Web.dll"
    process = subprocess.Popen(["dotnet", str(assembly)], cwd=APP,
        env=env, stdout=log, stderr=subprocess.STDOUT,
        creationflags=subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0)
    try:
        for _ in range(90):
            if process.poll() is not None: raise RuntimeError(f"Arranque falhou. Consultar {RUN / 'server.log'}")
            try:
                status, page, headers = request("/pt/")
                if status == 200 and "Project Energy" in page and "/pt/contacto/" in page: break
            except (OSError, TimeoutError): pass
            time.sleep(1)
        else: raise RuntimeError(f"Timeout de arranque. Consultar {RUN / 'server.log'}")

        if args.images_only:
            verify_images()
            raise SystemExit(0)
        check("Homepage PT renderiza", status == 200 and "Project Energy" in page)
        check("Canonical usa domínio configurado", 'https://preview.example.test/pt/' in page)
        check("Indexação bloqueada até lançamento", headers.get("X-Robots-Tag") == "noindex, nofollow")
        pages = set(re.findall(r'href="(/(?:pt|en)/[^"?#]*)"', page))
        enstatus, enpage, _ = request("/en/")
        check("Homepage EN renderiza", enstatus == 200 and 'lang="en"' in enpage)
        for culture, markup, paths in (("pt", page, {"about": "/pt/sobre-nos/", "hseq": "/pt/hseq/", "local-content": "/pt/conteudo-local/"}),
                                       ("en", enpage, {"about": "/en/about-us/", "hseq": "/en/hseq/", "local-content": "/en/local-content/"})):
            for role, expected in paths.items():
                check("Secção " + culture + "/" + role, f'href="{expected}" data-home-section="{role}"' in markup)
        pages.update(re.findall(r'href="(/(?:pt|en)/[^"?#]*)"', enpage))
        if args.schema_only:
            with sqlite3.connect(RUN / "test.sqlite.db") as db:
                check("Migração mantém uma única propriedade", db.execute("SELECT COUNT(*) FROM cmsPropertyType WHERE Alias='sectionRole'").fetchone()[0] == 1)
            if args.upgrade_from:
                check("Novo arranque preserva valores e versões", content_snapshot(RUN / "test.sqlite.db") == previous_content)
            else:
                with sqlite3.connect(RUN / "test.sqlite.db") as db:
                    values = db.execute("SELECT d.* FROM umbracoPropertyData d JOIN cmsPropertyType p ON p.id=d.propertyTypeId WHERE p.Alias='sectionRole'").fetchall()
                check("Instalação nova preenche os identificadores", all(any(role in row for row in values) for role in ("about", "hseq", "local-content")))
            raise SystemExit(0)
        for path in sorted(pages):
            check("Página " + path, request(html.unescape(path))[0] == 200)
        check("CSS publicado", request("/css/site.css")[0] == 200)
        check("Readiness confirma conteúdo", request("/health/ready")[0] == 200)
        status, robots, _ = request("/robots.txt")
        check("Robots bloqueia indexação", status == 200 and "Disallow: /\n" in robots)
        check("Sitemap indisponível em pré-lançamento", request("/sitemap.xml")[0] == 404)
        check("Backoffice externo oculto", request("/umbraco", headers={"Host": "preview.example.test", "Cf-Ray": "smoke"})[0] == 404)
        check("HTTPS do proxy sem ciclo de redirects", request("/pt/", headers={"X-Forwarded-Proto": "https", "Host": "preview.example.test"})[0] == 200)
        check("POST sem token rejeitado", request("/forms/contact", b"Name=Test", {"Content-Type": "application/x-www-form-urlencoded"})[0] == 400)
        status, form, _ = request("/pt/contacto/")
        check("Formulário renderiza em PT", status == 200 and 'action="/forms/contact"' in form)
        check("Política PT no formulário", 'href="/pt/privacidade/"' in form)
        token = html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', form).group(1))
        fields = {"__RequestVerificationToken": token, "Name": "Smoke Test", "Email": "visitor@example.test",
            "Message": "Pedido sintético de integração.", "Consent": "true", "EnquiryType": "quote",
            "Culture": "pt", "ReturnUrl": "/pt/contacto/"}
        status, _, post_headers = request("/forms/contact", urllib.parse.urlencode(fields).encode(), {"Content-Type": "application/x-www-form-urlencoded"})
        check("Pedido com token enviado para SMTP local", status == 302 and SmtpHandler.messages == 1)
        status, confirmation, _ = request(post_headers["Location"].split("#")[0])
        check("Confirmação de envio renderiza", status == 200 and "Pedido enviado." in confirmation)
        status, enform, _ = request("/en/contact/")
        check("Formulário renderiza em EN", status == 200 and 'action="/forms/contact"' in enform)
        check("Política EN no formulário", 'href="/en/privacy/"' in enform)
        fields["Culture"] = "en"
        fields["ReturnUrl"] = "/en/contact/"
        status, _, enheaders = request("/forms/contact", urllib.parse.urlencode(fields).encode(), {"Content-Type": "application/x-www-form-urlencoded"})
        check("Contacto EN envia para SMTP local", status == 302 and SmtpHandler.messages == 2)
        check("Confirmação EN renderiza", "Enquiry sent." in request(enheaders["Location"].split("#")[0])[1])
        fields["Email"] = "invalid"
        fields["Consent"] = "false"
        status, _, _ = request("/forms/contact", urllib.parse.urlencode(fields).encode(), {"Content-Type": "application/x-www-form-urlencoded"})
        check("Validação HTTP impede envio inválido", status == 302 and SmtpHandler.messages == 2)
        for _ in range(5):
            status, _, _ = request("/forms/contact", urllib.parse.urlencode(fields).encode(), {"Content-Type": "application/x-www-form-urlencoded"})
        check("Limite de pedidos aplicado", status == 429)
        with sqlite3.connect(RUN / "test.sqlite.db") as db:
            check("Modelo tem uma única propriedade de secção", db.execute("SELECT COUNT(*) FROM cmsPropertyType WHERE Alias='sectionRole'").fetchone()[0] == 1)
        if args.upgrade_from:
            check("Migração preserva valores e versões de conteúdo", content_snapshot(RUN / "test.sqlite.db") == previous_content)
    finally:
        process.terminate()
        try: process.wait(timeout=15)
        except subprocess.TimeoutExpired: process.kill(); process.wait()
        smtp.shutdown(); smtp.server_close()
        if image_fixture is not None:
            (image_fixture / "source.png").unlink(missing_ok=True)
            image_fixture.rmdir()  # Apenas a pasta vazia criada por este teste; nunca apagar recursivamente.
        (RUN / "results.json").write_text(json.dumps(results, ensure_ascii=False, indent=2), encoding="utf-8")
        print("Resultados: " + str(RUN / "results.json"), flush=True)
