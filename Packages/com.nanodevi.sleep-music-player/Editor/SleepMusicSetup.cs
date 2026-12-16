using System;
using System.Collections.Generic;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;
using Object = UnityEngine.Object;

public static partial class SleepMusicConfigUtility
{
    // Optional host integrations can refresh an existing installation after binding or changing the API.
    public static event Action<SleepMusicLyricsController> PlayerSynced;

    const string Setup = "同步眠境音乐舞台";

    public static bool TryEndpoint(SleepMusicLyricsController ctrl, out string domain, out string path, out string error)
    {
        domain = (ctrl.apiDomain ?? "").Trim().TrimEnd('/');
        path = (ctrl.directPathTemplate ?? "").Trim();
        error = "";
        if (!Uri.TryCreate(domain, UriKind.Absolute, out var uri) ||
            (uri.Scheme != "https" && uri.Scheme != "http") || uri.Host.Length == 0 ||
            uri.UserInfo.Length != 0 || uri.Fragment.Length != 0 || domain.IndexOfAny(new[]{' ', '\\', '\n', '\r'}) >= 0)
        {
            error = "API 基础域名需要完整的 http(s)://域名，可包含端口。";
            return false;
        }

        // A pasted direct URL is a common first-time setup. Preserve unescaped template parameters.
        int hostStart = domain.IndexOf("://", StringComparison.Ordinal) + 3;
        int split = domain.IndexOfAny(new[]{'/', '?'}, hostStart);
        if (split >= 0)
        {
            var pasted = domain.Substring(split);
            if (!pasted.StartsWith("/") || !pasted.Contains("?") || !pasted.EndsWith("=") ||
                (path.Length > 0 && path != DefaultDirectPath && path != pasted))
            {
                error = "基础域名只填协议与域名，将 /play?url= 等路径填入直链输入前缀。";
                return false;
            }
            path = pasted;
            domain = domain.Substring(0, split);
        }
        if (path.Length == 0 || path.Contains("://") || path.StartsWith("//") ||
            path.IndexOfAny(new[]{' ', '#', '\\', '\r', '\n'}) >= 0 ||
            (!path.EndsWith("=") && !path.EndsWith("/")))
        {
            error = "直链输入前缀需填写可拼接链接的路径，例如 /play?url=，请勿重复填写域名。";
            return false;
        }
        if (!path.StartsWith("/")) path = "/" + path;
        return true;
    }

    static void SaveChanges(Object obj)
    {
        EditorUtility.SetDirty(obj);
        if (PrefabUtility.IsPartOfPrefabInstance(obj))
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
    }

    static void SetInput(VRCUrlInputField input, VRCUrl value)
    {
        if (!input || input.GetUrl()?.Get() == value.Get()) return;
        Undo.RecordObject(input, Setup);
        input.SetUrl(value);
        SaveChanges(input);
    }

    // Keep the standalone package independent of the ProTV assembly. Use the control's serialized
    // references because AlternateUrl precedes MainUrl in the V2 prefab, even while hidden.
    static UdonSharpBehaviour ProTVControls(SleepMusicLyricsController ctrl)
    {
        Component player = ctrl.rawUdonPlayer ? (Component)ctrl.rawUdonPlayer : ctrl.playerController;
        if (!player || player.gameObject.scene != ctrl.gameObject.scene) return null;
        UdonSharpBehaviour match = null;
        foreach (var candidate in player.GetComponentsInChildren<UdonSharpBehaviour>(true))
        {
            if (!candidate || candidate.GetType().FullName != "ArchiTech.ProTV.MediaControls") continue;
            using var so = new SerializedObject(candidate);
            var tv = so.FindProperty("tv")?.objectReferenceValue as Component;
            if (!tv || tv.gameObject != player.gameObject) continue;
            if (match) return null;
            match = candidate;
        }
        return match;
    }

    static void SyncPlayerInput(SleepMusicLyricsController ctrl, string previous)
    {
        var controls = ProTVControls(ctrl);
        if (controls)
        {
            using var so = new SerializedObject(controls);
            var main = so.FindProperty("mainUrlInput")?.objectReferenceValue as VRCUrlInputField;
            var alt = so.FindProperty("alternateUrlInput")?.objectReferenceValue as VRCUrlInputField;
            var defaultUrl = so.FindProperty("mainUrlDefault.url");
            string prefix = ctrl.fixedInputPrefix.Get();
            if (!main || defaultUrl == null) return;
            string old = defaultUrl.stringValue;
            bool Placeholder(string text) => string.IsNullOrEmpty(text) || text == previous || text == prefix ||
                text == old || text == BuildUrl(DefaultDomain, DefaultDirectPath, DefaultWorldId, DefaultPoolName, 0);
            if (alt && alt != main && !VRCUrl.IsNullOrEmpty(alt.GetUrl()) && Placeholder(alt.GetUrl().Get()) &&
                string.IsNullOrEmpty(so.FindProperty("alternateUrlDefault.url")?.stringValue))
                SetInput(alt, VRCUrl.Empty);
            if (Placeholder(main.GetUrl()?.Get())) SetInput(main, ctrl.fixedInputPrefix);
            ctrl.urlInputField = main;
            defaultUrl.stringValue = prefix;
            if (so.ApplyModifiedProperties())
            {
                var backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(controls);
                Undo.RecordObject(backing, Setup);
                UdonSharpEditorUtility.CopyProxyToUdon(controls);
                SaveChanges(backing);
                SaveChanges(controls);
            }
            // A new prefab may only acquire its native events at build time.
            var send = so.FindProperty("sendInputs")?.objectReferenceValue as Button;
            TryExtractSubmitEvent(send, ctrl, out var target, out var method);
            ctrl.playerSubmitTarget = target ? target : UdonSharpEditorUtility.GetBackingUdonBehaviour(controls);
            ctrl.playerSubmitEvent = target ? method : "ChangeMedia";
        }
        else if (ctrl.urlInputField)
        {
            var current = ctrl.urlInputField.GetUrl()?.Get();
            if (string.IsNullOrEmpty(current) || current == previous)
                SetInput(ctrl.urlInputField, ctrl.fixedInputPrefix);
        }
    }

    static void FinishBinding(SleepMusicLyricsController ctrl, GameObject root)
    {
        if (!ProTVControls(ctrl))
        {
            var field = root ? root.GetComponentInChildren<VRCUrlInputField>(true) : ctrl.urlInputField;
            if (field)
            {
                ctrl.urlInputField = field;
                TryExtractSubmitEvent(field, ctrl, out ctrl.playerSubmitTarget, out ctrl.playerSubmitEvent);
            }
        }
        if (VRCUrl.IsNullOrEmpty(ctrl.fixedInputPrefix))
            ctrl.fixedInputPrefix = new VRCUrl(BuildUrl(ctrl.apiDomain, ctrl.directPathTemplate, ctrl.worldId, ctrl.poolName, 0));
        SyncPlayerInput(ctrl, ctrl.fixedInputPrefix.Get());
        SafeCopyProxyToUdon(ctrl);
        PlayerSynced?.Invoke(ctrl);
    }

    // Restore missing rows in old or unpacked stages. Reuse authored text and scene overrides.
    public static void EnsureTranslationRows(SleepMusicLyricsController ctrl)
    {
        if (!ctrl.musicStageRoot || !ctrl.activeTranslationText || ctrl.lyricLineTexts?.Length != 5) return;
        using var so = new SerializedObject(ctrl);
        var rows = so.FindProperty("translationLineTexts");
        rows.arraySize = 5;
        var used = new HashSet<Text> { ctrl.activeTranslationText };
        rows.GetArrayElementAtIndex(2).objectReferenceValue = ctrl.activeTranslationText;
        var parent = ctrl.musicStageRoot.transform;
        for (int i = 0; i < 5; i++)
        {
            if (i == 2 || !ctrl.lyricLineTexts[i]) continue;
            var slot = rows.GetArrayElementAtIndex(i);
            var sub = slot.objectReferenceValue as Text;
            if (sub && used.Add(sub)) continue;
            string name = "LyricTranslation_" + i;
            sub = parent.Find(name)?.GetComponent<Text>();
            if (!sub || !used.Add(sub))
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Text));
                Undo.RegisterCreatedObjectUndo(go, Setup);
                go.layer = ctrl.activeTranslationText.gameObject.layer;
                go.transform.SetParent(parent, false);
                sub = go.GetComponent<Text>();
                sub.font = ctrl.lyricLineTexts[i].font;
                sub.alignment = ctrl.lyricLineTexts[i].alignment;
                sub.material = ctrl.activeTranslationText.material;
                sub.supportRichText = false;
                sub.raycastTarget = false;
                sub.color = i == 1 || i == 3 ? new Color32(230,229,228,154) : new Color32(225,224,224,108);
                used.Add(sub);
            }
            slot.objectReferenceValue = sub;
        }
        so.ApplyModifiedProperties();
    }

    static IEnumerable<string> SetupWarnings(SleepMusicLyricsController ctrl)
    {
        if (!TryEndpoint(ctrl, out var domain, out var path, out var error)) yield return error;
        else if (domain != ctrl.apiDomain || path != ctrl.directPathTemplate ||
                 ctrl.fixedInputPrefix?.Get() != BuildUrl(domain, path, ctrl.worldId, ctrl.poolName, 0) ||
                 ctrl.coverGpuUrls?.Length != ctrl.poolCapacity || ctrl.musicSlotUrls?.Length != ctrl.poolCapacity ||
                 (ctrl.poolCapacity > 0 && ctrl.coverGpuUrls[0]?.Get() != BuildUrl(domain, ctrl.coverPathTemplate, ctrl.worldId, ctrl.poolName, 0)))
            yield return "接口设置尚未同步，请点击「一键替换域名并同步音乐池」。";

        using var so = new SerializedObject(ctrl);
        var rows = so.FindProperty("translationLineTexts");
        var unique = new HashSet<Text>();
        for (int i = 0; i < 5; i++)
        {
            var text = i < rows.arraySize ? rows.GetArrayElementAtIndex(i).objectReferenceValue as Text : null;
            if (!text || !text.font || !unique.Add(text) || (i == 2 && text != ctrl.activeTranslationText) ||
                ctrl.lyricLineTexts?.Length != 5 || !ctrl.lyricLineTexts[i] || !ctrl.lyricLineTexts[i].font)
            {
                yield return "五行歌词或译文绑定不完整，请刷新排版并检查字体。";
                break;
            }
        }
        var backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(ctrl);
        if (unique.Count == 5 && backing && ctrl.gameObject.scene.IsValid())
        {
            bool synced = backing.publicVariables.TryGetVariableValue<Text[]>("translationLineTexts", out var stored) &&
                          stored != null && stored.Length == 5;
            for (int i = 0; synced && i < 5; i++)
                synced = stored[i] == rows.GetArrayElementAtIndex(i).objectReferenceValue;
            if (!synced) yield return "译文尚未同步至 Udon，请刷新排版。";
        }
        var controls = ProTVControls(ctrl);
        if (!controls) yield break;
        using var ui = new SerializedObject(controls);
        if (!ctrl.urlInputField || ui.FindProperty("mainUrlInput")?.objectReferenceValue != ctrl.urlInputField)
            yield return "未绑定 ProTV 主输入框，请重新绑定播放器。";
        if (ui.FindProperty("mainUrlDefault.url")?.stringValue != ctrl.fixedInputPrefix?.Get())
            yield return "ProTV 主输入框默认前缀不同步，请重新同步音乐池。";
        var alternate = ui.FindProperty("alternateUrlInput")?.objectReferenceValue as VRCUrlInputField;
        if (alternate && !VRCUrl.IsNullOrEmpty(alternate.GetUrl()) &&
            alternate.GetUrl().Get() == ctrl.fixedInputPrefix?.Get() &&
            string.IsNullOrEmpty(ui.FindProperty("alternateUrlDefault.url")?.stringValue))
            yield return "副输入框中残留了解析前缀，请重新同步音乐池。";
        if (!ctrl.playerSubmitTarget || string.IsNullOrEmpty(ctrl.playerSubmitEvent))
            yield return "未设置音乐池切歌事件，请重新绑定播放器。";
        foreach (var plugin in (ctrl.rawUdonPlayer ? (Component)ctrl.rawUdonPlayer : ctrl.playerController).GetComponentsInChildren<UdonSharpBehaviour>(true))
        {
            if (!plugin || plugin.GetType().Name != "MoonNookQueue") continue;
            using var queue = new SerializedObject(plugin);
            if (queue.FindProperty("controls")?.objectReferenceValue != controls) continue;
            if (queue.FindProperty("stage")?.objectReferenceValue != ctrl ||
                queue.FindProperty("driveStage")?.boolValue != true || !ctrl.coordinateDownloads ||
                queue.FindProperty("prefix.url")?.stringValue != ctrl.fixedInputPrefix?.Get() ||
                ctrl.playerSubmitTarget != UdonSharpEditorUtility.GetBackingUdonBehaviour(plugin) ||
                ctrl.playerSubmitEvent != "_Submit")
                yield return "ProTV 增强队列、提交事件或前缀未同步，请检查并安装控制台。";
        }
    }
}
