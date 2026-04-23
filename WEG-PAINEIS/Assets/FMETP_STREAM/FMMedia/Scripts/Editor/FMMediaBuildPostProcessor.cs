using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Callbacks;

using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using Debug = UnityEngine.Debug;
using System.Threading;

#if (UNITY_IOS || UNITY_VISIONOS) || UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
using UnityEditor.iOS.Xcode;
#endif

namespace FMSolution.FMMedia
{
    public class FMMediaBuildPostProcessor
    {
#if UNITY_WEBGL
        [PostProcessBuildAttribute(1)]
        public static void OnPostProcessBuild(BuildTarget target, string path)
        {
            if (target == BuildTarget.WebGL)
            {
                {
                    string[] filePathsJS = Directory.GetFiles(Application.dataPath, "*.wasm", SearchOption.AllDirectories);
                    foreach (string file in filePathsJS)
                    {
                        if (file.ToLower().Contains("libfmmedia.wasm"))
                        {
                            string parentFolderName = Directory.GetParent(file).Name;
                            if (parentFolderName.ToLower().Contains("webgl"))
                            {
                                byte[] _data = File.ReadAllBytes(file);
                                string fileName = Path.GetFileName(file);
                                File.WriteAllBytes(Path.Combine(path, fileName), _data);
                            }
                        }
                    }
                }
                {
                    string[] filePathsJS = Directory.GetFiles(Application.dataPath, "*.js", SearchOption.AllDirectories);
                    foreach (string file in filePathsJS)
                    {
                        if (file.ToLower().Contains("libfmmedia.js"))
                        {
                            string parentFolderName = Directory.GetParent(file).Name;
                            if (parentFolderName.ToLower().Contains("webgl"))
                            {
                                byte[] _data = File.ReadAllBytes(file);
                                string fileName = Path.GetFileName(file);
                                File.WriteAllBytes(Path.Combine(path, fileName), _data);
                            }
                        }
                    }
                }
            }
        }
#elif (UNITY_IOS || UNITY_VISIONOS)
    [PostProcessBuildAttribute(1)]
    public static void OnPostProcessBuild(BuildTarget target, string path)
    {
        //if (target == BuildTarget.iOS || target == BuildTarget.VisionOS)
        {
            PBXProject project = new PBXProject();
            string targetGUID = "";

#if UNITY_IOS
            string sPath = PBXProject.GetPBXProjectPath(path);
            project.ReadFromFile(sPath);
#if !UNITY_2019_3_OR_NEWER
            targetGUID = project.TargetGuidByName("Unity-iPhone");
#else
            //targetGUID = project.TargetGuidByName("UnityFramework");
            targetGUID = project.GetUnityFrameworkTargetGuid();
#endif
#elif UNITY_VISIONOS
            string xcodeFolderPath = path;
            string xcodeProjectRoot = "Unity-VisionOS" + ".xcodeproj";
            string sPath = Path.Combine(xcodeFolderPath, xcodeProjectRoot, "project.pbxproj");
            //targetGUID = project.TargetGuidByName("Unity-VisionOS");

            project.ReadFromFile(sPath);
            //targetGUID = project.TargetGuidByName("UnityFramework");
            targetGUID = project.GetUnityFrameworkTargetGuid();
#endif

            //string targetGUID = project.GetUnityFrameworkTargetGuid(); //this might work?
            //string targetGUID = project.TargetGuidByName(targetName);

            ModifyAsDesired(project, targetGUID);

            File.WriteAllText(sPath, project.WriteToString());

                //Photo Album access?
                //ModifyPlist(Path.GetDirectoryName(Path.GetDirectoryName(sPath)));

                Debug.Log("Not write....write to path: " + sPath);
            }
    }

    static void ModifyAsDesired(PBXProject project, string targetGUID)
    {
        Debug.Log("FM Build Settings: added Other Linker Flag for XCode");
        //ref: https://developer.apple.com/documentation/xcode-release-notes/xcode-15-release-notes#Linking
        //project.AddBuildProperty(g, "OTHER_LDFLAGS", "-Wl");//fixed XCode 15 bug
        //project.AddBuildProperty(g, "OTHER_LDFLAGS", "-ld_classic");//fixed XCode 15 bug, but this class is not found in older version of XCode or Mac OS
        //project.AddBuildProperty(g, "OTHER_LDFLAGS", "-lfmmedia");

        AddBuildPropertyIfNotExists(project, targetGUID, "OTHER_LDFLAGS", "-Wl,-ld_classic");
        AddBuildPropertyIfNotExists(project, targetGUID, "OTHER_LDFLAGS", "-lfmmedia");

            project.AddFrameworkToProject(targetGUID, "AVFoundation.framework", false);
            project.AddFrameworkToProject(targetGUID, "Foundation.framework", false);
            project.AddFrameworkToProject(targetGUID, "CoreFoundation.framework", false);
            project.AddFrameworkToProject(targetGUID, "CoreMedia.framework", false);
            project.AddFrameworkToProject(targetGUID, "CoreVideo.framework", false);
            project.AddFrameworkToProject(targetGUID, "VideoToolbox.framework", false);
            project.AddFrameworkToProject(targetGUID, "CoreGraphics.framework", false);
            project.AddFrameworkToProject(targetGUID, "ImageIO.framework", false);
            project.AddFrameworkToProject(targetGUID, "UniformTypeIdentifiers.framework", false);
        }

    private static void AddBuildPropertyIfNotExists(PBXProject project, string targetGUID, string propertyName, string flag)
    {
        // Get the current values of the build property
        string[] existingValues = project.GetBuildPropertyForAnyConfig(targetGUID, propertyName)?.Split(' ') ?? new string[0];

        // Check if the flag already exists
        if (!System.Array.Exists(existingValues, value => value == flag))
        {
            project.AddBuildProperty(targetGUID, propertyName, flag);
        }
    }


    private static void ModifyPlist(string pathToBuiltProject)
    {
        string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");

        PlistDocument plist = new PlistDocument();
        plist.ReadFromFile(plistPath);

        PlistElementDict rootDict = plist.root;

        // Enable file sharing
        rootDict.SetBoolean("UIFileSharingEnabled", true);

        // Optional: Allow opening files via Files app
        rootDict.SetBoolean("LSSupportsOpeningDocumentsInPlace", true);

        // Save back to Info.plist
        plist.WriteToFile(plistPath);

        Debug.Log("FM Build Settings: Info.plist updated with UIFileSharingEnabled");
    }

        //#elif UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
#elif UNITY_STANDALONE_OSX

    [PostProcessBuildAttribute(1)]
    public static void OnPostProcessBuild(BuildTarget target, string path)
    {
        if (target == BuildTarget.StandaloneOSX)
        {
            bool isApp = Path.HasExtension(path);

            if (isApp)
            {
                Debug.Log("[FMSolution] App fix: added RUNPATH_SEARCH_PATHS: @executable_path/PlugIns");
                string appPath = path;

                // Check if the app path exists
                if (Directory.Exists(appPath))
                {
                    string arguments = $@"-add_rpath ""@executable_path/PlugIns"" ""@executable_path/Contents/MacOS/libfmmedia""";
                    RunCommand("install_name_tool", arguments);
                }
                else
                {
                    Debug.LogError("App path does not exist: " + appPath);
                }
            }
            else
            {
                Debug.Log("[FMSolution] Xcode fix: added RUNPATH_SEARCH_PATHS: @executable_path/PlugIns");
                string xcodeFolderPath = path;
                string xcodeProjectRoot = Path.GetFileNameWithoutExtension(path) + ".xcodeproj";
                PBXProject project = new PBXProject();
                string sPath = Path.Combine(xcodeFolderPath, xcodeProjectRoot, "project.pbxproj");
                project.ReadFromFile(sPath);

                string tn = PlayerSettings.productName;
                string g = project.TargetGuidByName(tn);
                ModifyAsDesired(project, g);
                File.WriteAllText(sPath, project.WriteToString());
            }
        }
    }

    private static void ModifyAsDesired(PBXProject project, string g)
    {
        project.AddBuildProperty(g, "LD_RUNPATH_SEARCH_PATHS", "@executable_path/PlugIns");
    }

    private static void RunCommand(string command, string arguments)
    {
        ProcessStartInfo pro = new ProcessStartInfo
        {
            FileName = command,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        Process process = Process.Start(pro);
        process.WaitForExit();
    }
#elif UNITY_STANDALONE_WIN
        [PostProcessBuildAttribute(1)]
        public static void OnPostProcessBuild(BuildTarget target, string path)
        {
            string rootAssetsPath = Application.dataPath; // Set your root path here
            string keyword = "Windows";
            string libraryName = "libfmmedia.dll";
            string[] directories_Assets = FindSubfoldersWithKeyword(rootAssetsPath, keyword);

            string relativeSourcePath = "";
            if (directories_Assets.Length > 0)
            {
                foreach (var dir in directories_Assets)
                {
#if UNITY_EDITOR_OSX || UNITY_EDITOR_LINUX
                    string _tmpTarget = Path.Combine(dir, libraryName);
#elif UNITY_EDITOR_WIN
                    string _tmpTarget = Path.Combine(dir.Replace("/", "\\"), libraryName);
#endif
                    if (File.Exists(_tmpTarget)) relativeSourcePath = _tmpTarget;
                }

                if (!File.Exists(relativeSourcePath))
                {
                    string rootPackageCachePath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "PackageCache"); // Set your root path here
                    string[] directories_PackageCache = FindSubfoldersWithKeyword(rootPackageCachePath, keyword);
                    if (directories_PackageCache.Length > 0)
                    {
                        foreach (var dir in directories_PackageCache)
                        {
        #if UNITY_EDITOR_OSX || UNITY_EDITOR_LINUX
                            string _tmpTarget = Path.Combine(dir, libraryName);
        #elif UNITY_EDITOR_WIN
                            string _tmpTarget = Path.Combine(dir.Replace("/", "\\"), libraryName);
        #endif
                            if (File.Exists(_tmpTarget)) relativeSourcePath = _tmpTarget;
                        }
                    }
                }

                if (!string.IsNullOrEmpty(relativeSourcePath))
                {
                    bool isApp = Path.HasExtension(path);
                    string sourcePath = Path.Combine(Application.dataPath, relativeSourcePath);
                    string folderDirectory = Directory.GetParent(path).ToString();

                    string appName = Path.GetFileNameWithoutExtension(path);
                    string destinationPath = Path.Combine(folderDirectory, $@"{appName}_Data", "Plugins", "x86_64");

                    if (!Directory.Exists(destinationPath)) Directory.CreateDirectory(destinationPath);

                    string destinationFile = Path.Combine(destinationPath, libraryName);
                    try
                    {
                        File.Copy(sourcePath, destinationFile, overwrite: true);
                    }
                    catch { }
                }
            }
        }

        static string[] FindSubfoldersWithKeyword(string rootPath, string keyword)
        {
            // Search recursively for directories with the specified keyword
            return Directory.GetDirectories(rootPath, $"*{keyword}*", SearchOption.AllDirectories);
        }
#endif
    }
}