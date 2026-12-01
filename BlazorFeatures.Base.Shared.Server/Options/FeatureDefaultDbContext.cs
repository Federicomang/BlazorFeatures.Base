using Microsoft.EntityFrameworkCore;

namespace BlazorFeatures.Base.Server.Options
{
    internal interface IFeatureDefaultDbContext
    {
        public Type DbContextType { get; }
        public string ConnectionString { get; }
    }

    internal class FeatureDefaultDbContext<T>(string connectionString) : IFeatureDefaultDbContext where T : DbContext
    {
        public Type DbContextType => typeof(T);
        public string ConnectionString => connectionString;
    }
}
