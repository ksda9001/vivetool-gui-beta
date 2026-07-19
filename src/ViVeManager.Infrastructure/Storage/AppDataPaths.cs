namespace ViVeManager.Infrastructure.Storage;

public static class AppDataPaths
{
    public static string GetRoot()
    {
        try
        {
            return Windows.Storage.ApplicationData.Current.LocalFolder.Path;
        }
        catch (InvalidOperationException)
        {
            return GetUnpackagedRoot();
        }
        catch (TypeInitializationException)
        {
            return GetUnpackagedRoot();
        }
    }

    private static string GetUnpackagedRoot() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ViVeManager");
}
