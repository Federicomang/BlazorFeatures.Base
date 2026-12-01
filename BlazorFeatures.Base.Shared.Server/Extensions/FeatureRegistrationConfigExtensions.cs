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
            throw new InvalidOperationException("No default DbContext is configured. Use SetDefaultDb<T>() or configure the adapter's DbContext override.");
        }

        public static string GetDefaultDbConnectionString(this FeatureRegistrationConfig instance)
        {
            if (instance.TryGetInternalValue(FeatureConfigConstants.DefaultDb, out var value) && value is IFeatureDefaultDbContext options)
            {
                return options.ConnectionString;
            }
            throw new InvalidOperationException("No default database connection string is configured. Use SetDefaultDb<T>() or configure the adapter's connection string override.");
        }
    }
}
