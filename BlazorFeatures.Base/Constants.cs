using System.Runtime.InteropServices;

namespace BlazorFeatures.Base
{
    public class Constants
    {
        public const string ApplicationRenderTypeKey = "FeatureApplicationRenderType";
        public const string JsonSerializerOptionsKey = "FeatureJsonSerializerOptions";

        public static bool IsClientEnvironment => RuntimeInformation.ProcessArchitecture == Architecture.Wasm;
        public static bool IsServerEnvironment => !IsClientEnvironment;
    }
}
