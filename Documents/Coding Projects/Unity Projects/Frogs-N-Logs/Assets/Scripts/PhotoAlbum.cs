using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// PhotoAlbum (added Dec 2026): where the pictures from photo mode go. They're kept with the game's
// own files, for the photo pages at the back of the scrapbook, and can be saved or shared from there:
//
//   web            a download, or the share sheet on a phone or tablet (Plugins/WebGL/FrogsPhotos.jslib)
//   Windows, Mac,
//   Linux          Pictures / Frogs-N-Logs
//   Android        the gallery, in Pictures / Frogs-N-Logs
//   iPhone, iPad   the share sheet: Save Image, Messages, AirDrop... (Plugins/Apple/FrogsPhotos.mm)
//   Apple TV       nowhere to save to, so they just live in the scrapbook
//
// Pictures stay on this device: they aren't part of save codes or cloud saves.
public static class PhotoAlbum
{
    public const int Room = 24;

    public static string Folder { get { return Path.Combine(Application.persistentDataPath, TestFolder ?? "photos"); } }
    public static string TestFolder; // (the play tests have an album of their own)

    // Newest first.
    public static List<string> All()
    {
        var list = new List<string>();
        try
        {
            if (Directory.Exists(Folder)) list.AddRange(Directory.GetFiles(Folder, "*.jpg"));
        }
        catch (Exception e) { Debug.LogWarning("[Photos] Couldn't look in the album: " + e.Message); }
        list.Sort((a, b) => string.CompareOrdinal(Path.GetFileName(b), Path.GetFileName(a)));
        return list;
    }

    public static int Count { get { return All().Count; } }
    public static bool Full { get { return Count >= Room; } }

    // Puts a picture in. Returns where it is, or null if there's no room (or no space left).
    public static string Keep(byte[] jpg, DateTime when)
    {
        if (jpg == null || Full) return null;
        try
        {
            Directory.CreateDirectory(Folder);
            string path = Path.Combine(Folder, "Frogs-N-Logs " + when.ToString("yyyy-MM-dd HH.mm.ss") + ".jpg");
            for (int i = 2; File.Exists(path); i++) path = Path.Combine(Folder, "Frogs-N-Logs " + when.ToString("yyyy-MM-dd HH.mm.ss") + " (" + i + ").jpg");
            File.WriteAllBytes(path, jpg);
            Flush();
            return path;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Photos] Couldn't keep the photo: " + e.Message);
            return null;
        }
    }

    public static void ThrowAway(string path)
    {
        try { if (path != null && File.Exists(path)) File.Delete(path); }
        catch (Exception e) { Debug.LogWarning("[Photos] Couldn't throw the photo away: " + e.Message); }
        Flush();
    }

    public static byte[] Bytes(string path)
    {
        try { return File.ReadAllBytes(path); }
        catch (Exception e) { Debug.LogWarning("[Photos] Couldn't open the photo: " + e.Message); return null; }
    }

    public static Texture2D Load(string path)
    {
        byte[] jpg = Bytes(path);
        if (jpg == null) return null;
        var t = new Texture2D(2, 2, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
        if (t.LoadImage(jpg)) return t;
        UnityEngine.Object.Destroy(t);
        return null;
    }

    // "Dec 24", for under a picture.
    public static string DayOf(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        DateTime d;
        int at = "Frogs-N-Logs ".Length;
        if (name.Length >= at + 10 && DateTime.TryParseExact(name.Substring(at, 10), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d))
            return d.ToString("MMM d", System.Globalization.CultureInfo.InvariantCulture);
        return "";
    }

    // ---------------------------------------------------------------- out into the world

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern int FrogsPhotoSave(string name, byte[] bytes, int length);
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern int FrogsPhotoCanShare();
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void FrogsFilesFlush();
#elif UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void FrogsPhotoShare(string path);
#endif

    // In a browser the files only last if they're written through to its own storage.
    private static void Flush()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try { FrogsFilesFlush(); } catch (Exception) { }
#endif
    }

    public static bool CanSave
    {
        get { return !KeyBindings.IsTV; }
    }

    // A share sheet, or a plain save?
    public static bool Shares
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { return FrogsPhotoCanShare() == 1; } catch (Exception) { return false; }
#elif UNITY_IOS && !UNITY_EDITOR
            return true;
#else
            return false;
#endif
        }
    }

    public static string LastSaved; // (for the play tests)
    public static string PicturesFolder; // (and somewhere for them to save to)

    // Saves or shares a picture. Returns what to tell the player.
    public static string Save(byte[] jpg, string name)
    {
        LastSaved = null;
        if (jpg == null) return "That photo has gone missing";
        try
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return FrogsPhotoSave(name, jpg, jpg.Length) == 1 ? "" : "Saved to your downloads";
#elif UNITY_IOS && !UNITY_EDITOR
            string path = Path.Combine(Application.temporaryCachePath, name);
            File.WriteAllBytes(path, jpg);
            FrogsPhotoShare(path);
            return "";
#elif UNITY_ANDROID && !UNITY_EDITOR
            return SaveToGallery(jpg, name) ? "Saved to your gallery" : "This phone wouldn't let me save it";
#else
            string folder = PicturesFolder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Frogs-N-Logs");
            Directory.CreateDirectory(folder);
            LastSaved = Path.Combine(folder, name);
            File.WriteAllBytes(LastSaved, jpg);
            return "Saved in Pictures > Frogs-N-Logs";
#endif
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Photos] Couldn't save the photo: " + e.Message);
            return "Sorry, that didn't save";
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    // Android 10 and up: hand it to the gallery (no permission needed for your own pictures).
    private static bool SaveToGallery(byte[] jpg, string name)
    {
        using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
            if (version.GetStatic<int>("SDK_INT") < 29) return false;
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
        using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
        using (var values = new AndroidJavaObject("android.content.ContentValues"))
        using (var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
        {
            values.Call("put", "_display_name", name);
            values.Call("put", "mime_type", "image/jpeg");
            values.Call("put", "relative_path", "Pictures/Frogs-N-Logs");
            using (var all = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
            using (var spot = resolver.Call<AndroidJavaObject>("insert", all, values))
            {
                if (spot == null) return false;
                using (var stream = resolver.Call<AndroidJavaObject>("openOutputStream", spot))
                {
                    if (stream == null) return false;
                    stream.Call("write", (object)Array.ConvertAll(jpg, b => (sbyte)b));
                    stream.Call("close");
                }
                return true;
            }
        }
    }
#endif
}
