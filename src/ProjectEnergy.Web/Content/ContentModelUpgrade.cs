using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;

namespace ProjectEnergy.Web.Content;

/// <summary>Migração aditiva e repetível; não publica nem altera valores de páginas existentes.</summary>
public sealed class ContentModelUpgrade(IContentTypeService contentTypes, IDataTypeService dataTypes,
    IShortStringHelper shortStrings, ILogger<ContentModelUpgrade> logger)
{
    public async Task EnsureAsync()
    {
        var type = contentTypes.Get(ContentAliases.ContentPage);
        if (type is null || type.PropertyTypes.Any(p => p.Alias == ContentAliases.Props.SectionRole)) return;
        var text = await dataTypes.GetAsync(Constants.DataTypes.Guids.TextstringGuid)
            ?? throw new InvalidOperationException("Editor de texto Umbraco em falta.");
        type.AddPropertyType(new PropertyType(shortStrings, text, ContentAliases.Props.SectionRole)
        {
            Name = "Secção da homepage",
            Description = "Identificador único: about, hseq ou local-content. Partilhado por PT/EN. Publicar após escolher.",
            Variations = ContentVariation.Nothing,
        }, "content");
        var result = await contentTypes.UpdateAsync(type, Constants.Security.SuperUserKey);
        if (!result.Success) throw new InvalidOperationException($"Migração sectionRole falhou: {result.Result}");
        logger.LogInformation("Modelo contentPage atualizado com sectionRole; conteúdo e rascunhos preservados.");
    }
}
