using BlazorFeatures.Abstractions.Enums;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace BlazorFeatures.Base.Shared.Web
{
    public class Constants
    {
        public static IComponentRenderMode? GetApplicationRenderMode(RenderType renderType)
        {
            return renderType switch
            {
                RenderType.Client => new InteractiveWebAssemblyRenderMode(),
                RenderType.Server => new InteractiveServerRenderMode(),
                _ => null,
            };
        }

        public class RenderModes
        {
            public const string Static = "Static";
            public const string Server = "Server";
            public const string WebAssembly = "WebAssembly";
        }
    }
}
