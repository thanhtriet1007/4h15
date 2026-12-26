// Minimal accurate Unity 6 API Stubs for offline Roslyn C# compile verification.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureWrapMode { Repeat, Clamp }
    public enum TextureFormat { RGBA32 }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public enum CameraClearFlags { Skybox, SolidColor, Depth, Nothing }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, SubsystemRegistration }
    public enum SpriteMeshType { FullRect, Tight }
    public enum ScreenOrientation { Portrait, LandscapeLeft, LandscapeRight, AutoRotation }
    public static class SleepTimeout { public const int NeverSleep = -1; public const int SystemSetting = -2; }
    public enum KeyCode { Escape = 27, Tab = 9, Alpha1 = 49, Alpha2 = 50 }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public class RequireComponent : Attribute
    {
        public RequireComponent(Type requiredComponent) { }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType = RuntimeInitializeLoadType.AfterSceneLoad) { }
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float magnitude => (float)Math.Sqrt(x * x + y * y);
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static float Distance(Vector2 a, Vector2 b) => (float)Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y));
    }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Vector4 zero => new Vector4(0, 0, 0, 0);
        public static bool operator ==(Vector4 a, Vector4 b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;
        public static bool operator !=(Vector4 a, Vector4 b) => !(a == b);
        public override bool Equals(object o) => o is Vector4 v && this == v;
        public override int GetHashCode() => 0;
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public Vector2 position => new Vector2(x, y);
        public Vector2 size => new Vector2(width, height);
        public float xMin => x;
        public float xMax => x + width;
        public float yMin => y;
        public float yMax => y + height;
        public static bool operator !=(Rect a, Rect b) => a.x != b.x || a.y != b.y || a.width != b.width || a.height != b.height;
        public static bool operator ==(Rect a, Rect b) => !(a != b);
        public override bool Equals(object o) => o is Rect r && this == r;
        public override int GetHashCode() => 0;
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1, 1);
        public static Color black => new Color(0, 0, 0, 1);
        public static Color clear => new Color(0, 0, 0, 0);
        public static Color Lerp(Color a, Color b, float t) => a;
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
    }

    public class RectOffset
    {
        public int left, right, top, bottom;
        public RectOffset(int l, int r, int t, int b) { left = l; right = r; top = t; bottom = b; }
    }

    public class Object
    {
        public string name;
        public static void Destroy(Object o) { }
        public static void DontDestroyOnLoad(Object o) { }
        public static T FindFirstObjectByType<T>() where T : Object => default;
        public static T FindAnyObjectByType<T>() where T : Object => default;
    }

    public class Component : Object
    {
        public GameObject gameObject { get; } = new GameObject();
        public Transform transform { get; } = new Transform();
        public T GetComponent<T>() => default;
        public T GetComponentInChildren<T>() => default;
        public T AddComponent<T>() where T : Component => default;
    }

    public class Behaviour : Component { public bool enabled; }
    public class MonoBehaviour : Behaviour { }
    public class ScriptableObject : Object
    {
        public static ScriptableObject CreateInstance(Type type) => new ScriptableObject();
    }

    public class Transform : Component
    {
        public int childCount => 0;
        public void SetParent(Transform p, bool worldPosStays) { }
        public void SetAsFirstSibling() { }
        public Transform GetChild(int i) => this;
    }

    public class RectTransform : Transform
    {
        public Vector2 anchorMin, anchorMax, offsetMin, offsetMax, pivot, anchoredPosition;
        public Rect rect;
    }

    public class GameObject : Object
    {
        public string tag;
        public Transform transform { get; } = new Transform();
        public bool activeSelf => true;
        public GameObject() { }
        public GameObject(string name) { this.name = name; }
        public GameObject(string name, params Type[] components) { this.name = name; }
        public T AddComponent<T>() where T : Component => default;
        public Component AddComponent(Type t) => default;
        public T GetComponent<T>() => default;
        public void SetActive(bool a) { }
    }

    public class Texture : Object { public FilterMode filterMode; public TextureWrapMode wrapMode; public int width, height; }
    public class Texture2D : Texture
    {
        public Texture2D(int w, int h, TextureFormat f, bool mip) { width = w; height = h; }
        public void SetPixels32(Color32[] cols) { }
        public void Apply() { }
    }
    public class Material : Object { public Texture mainTexture; }
    public class Sprite : Object
    {
        public Texture2D texture;
        public static Sprite Create(Texture2D tex, Rect r, Vector2 pivot, float ppu) => new Sprite { texture = tex };
        public static Sprite Create(Texture2D tex, Rect r, Vector2 pivot, float ppu, uint extrude, SpriteMeshType meshType, Vector4 border) => new Sprite { texture = tex };
    }
    public class Font : Object
    {
        public Material material = new Material();
#pragma warning disable CS0067
        public static event Action<Font> textureRebuilt;
#pragma warning restore CS0067
    }
    public class AudioClip : Object { }
    public class AudioListener : Behaviour { public static float volume; }
    public class AudioSource : Behaviour
    {
        public bool loop;
        public bool mute;
        public bool isPlaying => false;
        public float volume;
        public AudioClip clip;
        public void Play() { }
        public void PlayOneShot(AudioClip c, float scale = 1f) { }
    }
    public class Camera : Behaviour
    {
        public static Camera main => null;
        public bool orthographic;
        public Color backgroundColor;
        public CameraClearFlags clearFlags;
    }
    public class Canvas : Behaviour { public RenderMode renderMode; public bool pixelPerfect; }
    public class CanvasGroup : Behaviour { public float alpha = 1f; public bool blocksRaycasts = true; public bool interactable = true; }

    public static class Resources
    {
        public static T Load<T>(string path) where T : Object => default;
        public static T GetBuiltinResource<T>(string path) where T : Object => default;
    }

    public static class Application
    {
        public static int targetFrameRate;
        public static bool isMobilePlatform => false;
        public static string persistentDataPath => ".";
#pragma warning disable CS0067
        public static event Action quitting;
#pragma warning restore CS0067
        public static void Quit() { }
    }

    public static class GUIUtility
    {
        public static string systemCopyBuffer = "";
    }

    public static class Screen
    {
        public static int width = 1280, height = 720;
        public static float dpi = 96f;
        public static int sleepTimeout = -2;
        public static ScreenOrientation orientation = ScreenOrientation.LandscapeLeft;
        public static Rect safeArea = new Rect(0, 0, 1280, 720);
    }
    public static class Input
    {
        public static int touchCount => 0;
        public static bool multiTouchEnabled = true;
        public static bool GetKeyDown(KeyCode k) => false;
    }
    public static class Time { public static float time => 0f; public static float unscaledTime => 0f; public static float unscaledDeltaTime => 0.016f; }
    public static class PlayerPrefs
    {
        public static bool HasKey(string k) => false;
        public static string GetString(string k) => "";
        public static void SetString(string k, string v) { }
        public static void DeleteKey(string k) { }
        public static void Save() { }
    }
    public static class JsonUtility
    {
        public static string ToJson(object o, bool pretty = false) => "{}";
        public static T FromJson<T>(string json) => default;
    }
    public static class SystemInfo
    {
        public static string deviceUniqueIdentifier => "UNIT_TEST_DEVICE_SALT_4H15";
    }

    public static class Debug
    {
        public static bool isDebugBuild => false;
        public static void Log(object m) { }
        public static void LogWarning(object m) { }
        public static void LogError(object m) { }
    }
    public static class Mathf
    {
        public static float Abs(float f) => Math.Abs(f);
        public static float Clamp(float v, float min, float max) => Math.Max(min, Math.Min(max, v));
        public static int Clamp(int v, int min, int max) => Math.Max(min, Math.Min(max, v));
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float Floor(float f) => (float)Math.Floor(f);
        public static int FloorToInt(float f) => (int)Math.Floor(f);
        public static int CeilToInt(float f) => (int)Math.Ceiling(f);
        public static int RoundToInt(float f) => (int)Math.Round(f);
        public static float Sin(float f) => (float)Math.Sin(f);
        public static float Repeat(float t, float len) => t % len;
        public static float PingPong(float t, float len) => t % len;
    }
    public static class RectTransformUtility
    {
        public static bool ScreenPointToLocalPointInRectangle(RectTransform rt, Vector2 sp, Camera cam, out Vector2 lp)
        {
            lp = Vector2.zero;
            return true;
        }
        public static bool RectangleContainsScreenPoint(RectTransform rt, Vector2 sp, Camera cam = null) => true;
    }
}

namespace UnityEngine.Events
{
    public class UnityEvent { public void AddListener(Action a) { } }
}

namespace UnityEngine.UI
{
    using UnityEngine.Events;

    public class Graphic : MonoBehaviour
    {
        public Color color;
        public bool raycastTarget;
        public RectTransform rectTransform { get; } = new RectTransform();
    }

    public class Image : Graphic
    {
        public enum Type { Simple, Sliced }
        public Sprite sprite;
        public Type type;
        public bool preserveAspect;
        public float pixelsPerUnitMultiplier = 1f;
    }

    public class Text : Graphic
    {
        public string text;
        public Font font;
        public int fontSize;
        public float lineSpacing = 1f;
        public TextAnchor alignment;
        public HorizontalWrapMode horizontalOverflow;
        public VerticalWrapMode verticalOverflow;
        public bool supportRichText;
    }

    public struct ColorBlock { public Color normalColor, highlightedColor, pressedColor, disabledColor; }

    public class Selectable : MonoBehaviour
    {
        public enum Transition { None, ColorTint }
        public Transition transition;
        public Graphic targetGraphic;
        public ColorBlock colors;
        public bool interactable = true;
    }

    public class Button : Selectable
    {
        public UnityEvent onClick { get; } = new UnityEvent();
    }

    public class Shadow : MonoBehaviour { public Color effectColor; public Vector2 effectDistance; }
    public class Outline : Shadow { }
    public class GraphicRaycaster : Behaviour { }
    public class Mask : Behaviour { public bool showMaskGraphic; }
    public class RectMask2D : Behaviour { }
    public class Scrollbar : Selectable
    {
        public enum Direction { LeftToRight, RightToLeft, BottomToTop, TopToBottom }
        public Direction direction;
        public RectTransform handleRect;
    }
    public class ScrollRect : Behaviour
    {
        public enum MovementType { Unrestricted, Elastic, Clamped }
        public enum ScrollbarVisibility { Permanent, AutoHide, AutoHideAndExpandViewport }
        public bool horizontal, vertical, inertia;
        public float scrollSensitivity, decelerationRate;
        public MovementType movementType;
        public RectTransform viewport, content;
        public Scrollbar verticalScrollbar;
        public ScrollbarVisibility verticalScrollbarVisibility;
    }
    public class LayoutElement : Behaviour { public float minHeight, preferredHeight; }
    public class HorizontalOrVerticalLayoutGroup : Behaviour
    {
        public float spacing;
        public RectOffset padding = new RectOffset(0, 0, 0, 0);
        public bool childControlWidth, childControlHeight, childForceExpandWidth, childForceExpandHeight;
    }
    public class VerticalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class HorizontalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class GridLayoutGroup : Behaviour
    {
        public enum Constraint { Flexible, FixedColumnCount, FixedRowCount }
        public Vector2 cellSize, spacing;
        public RectOffset padding = new RectOffset(0, 0, 0, 0);
        public Constraint constraint;
        public int constraintCount;
    }
    public class ContentSizeFitter : Behaviour
    {
        public enum FitMode { Unconstrained, MinSize, PreferredSize }
        public FitMode verticalFit;
    }
    public static class LayoutRebuilder
    {
        public static void ForceRebuildLayoutImmediate(RectTransform layoutRoot) { }
    }
    public class CanvasScaler : Behaviour
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize }
        public enum ScreenMatchMode { MatchWidthOrHeight, Expand, Shrink }
        public ScaleMode uiScaleMode;
        public Vector2 referenceResolution;
        public ScreenMatchMode screenMatchMode;
        public float matchWidthOrHeight;
        public float referencePixelsPerUnit = 100f;
    }
}

namespace UnityEngine.iOS
{
    [Flags]
    public enum SystemGestureDeferMode { None = 0, TopEdge = 1, LeftEdge = 2, BottomEdge = 4, RightEdge = 8 }
}

namespace UnityEngine.EventSystems
{
    public class EventSystem : Behaviour { public int pixelDragThreshold = 10; }
    public class StandaloneInputModule : Behaviour { }
    public class PointerEventData { public int pointerId = -1; public Vector2 position; public Vector2 delta; public Camera pressEventCamera; }
    public interface IPointerDownHandler { void OnPointerDown(PointerEventData eventData); }
    public interface IPointerClickHandler { void OnPointerClick(PointerEventData eventData); }
    public interface IDragHandler { void OnDrag(PointerEventData eventData); }
}

namespace UnityEditor
{
    using UnityEngine;

    [AttributeUsage(AttributeTargets.Class)] public class InitializeOnLoadAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class MenuItemAttribute : Attribute { public MenuItemAttribute(string item) { } }

    public enum UIOrientation { AutoRotation, LandscapeLeft }
    public enum TextureImporterType { Default, Sprite }
    public enum TextureImporterCompression { Uncompressed, Compressed }
    public enum FontRenderingMode { Smooth = 0, HintedSmooth = 1, HintedRaster = 2, OSDefault = 3 }
    public enum ScriptingImplementation { Mono2x = 0, IL2CPP = 1 }
    public enum ManagedStrippingLevel { Disabled = 0, Low = 1, Medium = 2, High = 3 }
    public enum Il2CppCompilerConfiguration { Debug = 0, Release = 1, Master = 2 }
    public enum Il2CppCodeGeneration { OptimizeSpeed = 0, OptimizeSize = 1 }
    public enum AndroidArchitecture { None = 0, ARMv7 = 1, ARM64 = 2 }
    public enum BuildTarget { StandaloneWindows64 = 19, iOS = 9, Android = 13, WebGL = 20 }

    public static class EditorPrefs
    {
        public static bool GetBool(string k, bool def = false) => def;
        public static void SetBool(string k, bool v) { }
    }
    public static class EditorUserBuildSettings
    {
        public static bool buildAppBundle;
    }
    public static class SessionState
    {
        public static bool GetBool(string k, bool def) => def;
        public static void SetBool(string k, bool v) { }
    }
    public static class EditorApplication { public static Action delayCall; public static bool isPlaying; }
    public static class PlayerSettings
    {
        public static string companyName, productName;
        public static UIOrientation defaultInterfaceOrientation;
        public static bool allowedAutorotateToPortrait, allowedAutorotateToPortraitUpsideDown, allowedAutorotateToLandscapeLeft, allowedAutorotateToLandscapeRight, runInBackground, statusBarHidden, stripEngineCode;
        public static void SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget t, string id) { }
        public static void SetScriptingBackend(UnityEditor.Build.NamedBuildTarget t, ScriptingImplementation s) { }
        public static void SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget t, ManagedStrippingLevel l) { }
        public static void SetIl2CppCompilerConfiguration(UnityEditor.Build.NamedBuildTarget t, Il2CppCompilerConfiguration c) { }
        public static void SetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget t, Il2CppCodeGeneration g) { }
        public static class iOS { public static UnityEngine.iOS.SystemGestureDeferMode deferSystemGesturesMode; }
        public static class Android { public static bool renderOutsideSafeArea; public static AndroidArchitecture targetArchitectures; public static bool minifyRelease; }
    }
}

namespace UnityEditor.Build
{
    public readonly struct NamedBuildTarget
    {
        public static readonly NamedBuildTarget Android = new NamedBuildTarget();
        public static readonly NamedBuildTarget iOS = new NamedBuildTarget();
        public static readonly NamedBuildTarget Standalone = new NamedBuildTarget();
        public static readonly NamedBuildTarget WebGL = new NamedBuildTarget();
    }

    public interface IPostprocessBuildWithReport
    {
        int callbackOrder { get; }
        void OnPostprocessBuild(UnityEditor.Build.Reporting.BuildReport report);
    }
}

namespace UnityEditor.Build.Reporting
{
    public class BuildSummary
    {
        public string outputPath = "";
        public UnityEditor.BuildTarget platform = UnityEditor.BuildTarget.StandaloneWindows64;
    }
    public class BuildReport
    {
        public BuildSummary summary = new BuildSummary();
    }
}

namespace UnityEditor
{
    using UnityEngine;
    public class AssetImporter
    {
        public static AssetImporter GetAtPath(string path) => null;
        public void SaveAndReimport() { }
    }
    public class TextureImporter : AssetImporter
    {
        public TextureImporterType textureType;
        public FilterMode filterMode;
        public TextureImporterCompression textureCompression;
        public bool mipmapEnabled;
        public float spritePixelsPerUnit;
        public Vector4 spriteBorder;
    }
    public class TrueTypeFontImporter : AssetImporter
    {
        public FontRenderingMode fontRenderingMode;
    }
    public static class AssetDatabase
    {
        public static string[] FindAssets(string filter, string[] folders) => Array.Empty<string>();
        public static string GUIDToAssetPath(string guid) => "";
        public static bool IsValidFolder(string path) => true;
        public static string CreateFolder(string parentFolder, string newFolderName) => "";
        public static T LoadAssetAtPath<T>(string path) where T : Object => default;
        public static void CreateAsset(Object asset, string path) { }
        public static void SaveAssets() { }
    }
    public static class TypeCache
    {
        public static IList<Type> GetTypesDerivedFrom<T>() => Array.Empty<Type>();
    }
}

namespace UnityEngine.Rendering
{
    public class RenderPipelineAsset : ScriptableObject { }
    public static class GraphicsSettings
    {
        public static RenderPipelineAsset defaultRenderPipeline { get; set; }
    }
}
