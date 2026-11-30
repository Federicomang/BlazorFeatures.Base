using BlazorFeatures.Base.Server.Options;
using Microsoft.EntityFrameworkCore;

namespace BlazorFeatures.Base.Server.Extensions
{
    public static class FeatureConfigBuilderExtensions
    {
        public static void SetDefaultDb<T>(this FeatureConfigBuilder builder, string connectionString) where T : DbContext
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
            builder.InternalValues[FeatureConfigConstants.DefaultDb] = new FeatureDefaultDbContext<T>(connectionString);
        }
    }
}
