namespace ClamCalendar.Tests;

using System.Runtime.CompilerServices;

internal static class TestCulture
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        var british = CultureInfo.GetCultureInfo("en-GB");
        CultureInfo.DefaultThreadCurrentCulture = british;
        CultureInfo.CurrentCulture = british;
    }
}
