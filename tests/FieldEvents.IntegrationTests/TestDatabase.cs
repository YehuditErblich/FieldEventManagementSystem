namespace FieldEvents.IntegrationTests;

/// <summary>Test databases live on the local SQL Server instance and are recreated by each fixture.</summary>
internal static class TestDatabase
{
    public static string ConnectionString(string database) =>
        $@"Server=.\SQLEXPRESS;Database={database};Trusted_Connection=True;TrustServerCertificate=True";
}
