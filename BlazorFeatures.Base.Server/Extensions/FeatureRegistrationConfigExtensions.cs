using BlazorFeatures.Base.Server.Options;

namespace BlazorFeatures.Base.Server.Extensions
{
    public static class FeatureRegistrationConfigExtensions
    {
        public static Type GetDefaultDbContextType(this FeatureRegistrationConfig instance)
        {
            if(instance.TryGetInternalValue(FeatureConfigConstants.DefaultDb, out var value) && value is IFeatureDefaultDbContext options)
            {
                return options.DbContextType;
            }
            throw new InvalidOperationException($"Default DbContext type is not set");
        }

        public static string GetDefaultDbConnectionString(this FeatureRegistrationConfig instance)
        {
            if (instance.TryGetInternalValue(FeatureConfigConstants.DefaultDb, out var value) && value is IFeatureDefaultDbContext options)
            {
                return options.ConnectionString;
            }
            throw new InvalidOperationException($"Default DbContext type is not set");
        }
    }
}
