using BlazorFeatures.Abstractions.Enums;
using System.Reflection;

namespace BlazorFeatures.Base
{
    public sealed class FeatureAssemblyDescriptor
    {
        internal FeatureAssemblyDescriptor(
            Assembly assembly,
            RenderType renderType,
            bool isExplicitlyRegistered,
            Type[] types,
            Type[] registrationTypes)
        {
            Assembly = assembly;
            RenderType = renderType;
            IsExplicitlyRegistered = isExplicitlyRegistered;
            AllTypes = Array.AsReadOnly(types);
            RegistrationTypes = Array.AsReadOnly(registrationTypes);
        }

        public Assembly Assembly { get; }

        public RenderType RenderType { get; }

        public bool IsExplicitlyRegistered { get; }

        public IReadOnlyList<Type> RegistrationTypes { get; }

        internal IReadOnlyList<Type> AllTypes { get; }
    }
}
