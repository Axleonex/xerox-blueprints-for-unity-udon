using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class SeparationCheck
{
    public static void Run()
    {
        string output = Environment.GetEnvironmentVariable("XEROX_VERIFY_OUTPUT");
        try
        {
            Record(output);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            File.WriteAllText(Path.Combine(output, "PACKAGE-CLOSURE-ERROR.txt"), error.ToString());
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    public static void Record(string output)
    {
        var packages = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        var expected = Environment.GetEnvironmentVariable("XEROX_EXPECTED_PACKAGES").Split(';')
            .Where(item => item.Length > 0).Select(item => item.Split('=')).ToArray();
        string editor = Environment.GetEnvironmentVariable("XEROX_EXPECTED_EDITOR");
        if (Application.unityVersion != editor) throw new InvalidOperationException("Wrong editor " + Application.unityVersion);
        var roots = packages.Where(package => package.name.StartsWith("com.portalflow.", StringComparison.Ordinal)).ToArray();
        var resolved = string.Join(Environment.NewLine, packages.OrderBy(package => package.name)
            .Select(package => package.name + "=" + package.version + " | " + package.resolvedPath));
        File.WriteAllText(Path.Combine(output, "PACKAGES-RESOLVED.txt"), resolved);
        foreach (var pair in expected)
            if (!packages.Any(package => package.name == pair[0] && (pair.Length == 1 || package.version == pair[1])))
                throw new InvalidOperationException("Missing expected package version " + string.Join("=", pair));
        if (roots.Any(package => !expected.Any(entry => entry[0] == package.name)))
            throw new InvalidOperationException("Unexpected package from the other product.");
        if (expected.Any(entry => entry[0] == "com.portalflow.xerox") &&
            packages.Any(package => Path.GetFullPath(package.resolvedPath).StartsWith(
                @"G:\LapArt\Projects\PortalFlow\", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("An active package resolves within the old PortalFlow source.");
        File.WriteAllText(Path.Combine(output, "PACKAGE-CLOSURE-PASS.txt"), project);
    }
}
