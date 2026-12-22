using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public static class SetupRoomVideos
{
    [MenuItem("Ded Cartoons/Setup new room videos")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            throw new InvalidOperationException("Exit Play Mode before setting up the room.");
        }

        var scene = SceneManager.GetActiveScene();
        if (scene.name != "SampleScene")
        {
            throw new InvalidOperationException("Open Assets/Scenes/SampleScene.unity first.");
        }

        var canvas = FindRoot(scene, "Canvas").transform;
        var room = RequiredChild(canvas, "ROOM");
        var manager = FindRoot(scene, "Manager");
        var repisa = RequiredChild(room, "Repisa/Collider");
        var bats = room.Find("Murcielagos/BatVideoHitbox") ?? RequiredChild(room, "Murcielagos/Collider");
        var ambient = manager.GetComponent<AudioSource>();
        var background = room.GetComponent<VideoPlayer>();
        var peladoClip = RequiredAsset<VideoClip>("Assets/Assets/Pelado/PELADO TRIP.mp4");

        Undo.IncrementCurrentGroup();
        var group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Setup Ded Cartoons room videos");

        var blocker = CreateBlocker(canvas);
        var dander = RequiredChild(room, "Dander/Hitbox").GetComponent<FullscreenVideoSequence>();
        if (dander != null)
        {
            var danderSettings = new SerializedObject(dander);
            danderSettings.FindProperty("interactionBlocker").objectReferenceValue = blocker;
            danderSettings.ApplyModifiedProperties();
        }
        var pelado = ConfigureVideo(room, "PeladoTripVideo", "Assets/Assets/Pelado/PeladoAnim.renderTexture", peladoClip);
        var face = GetOrCreateHitbox(pelado.transform, "FaceHitbox");
        var faceRect = face.GetComponent<RectTransform>();
        Undo.RecordObject(faceRect, "Position portrait hitbox");
        faceRect.anchorMin = faceRect.anchorMax = new Vector2(.36f, .81f);
        faceRect.pivot = new Vector2(.5f, .5f);
        faceRect.anchoredPosition = Vector2.zero;
        faceRect.sizeDelta = new Vector2(185f, 230f);
        ConfigureSequence(face, pelado, background, ambient, blocker, "Videos/pelado-trip.mp4");

        var shelfHitbox = GetOrCreateHitbox(repisa.parent, "ShittyGuyHitbox");
        CopyRect(repisa.GetComponent<RectTransform>(), shelfHitbox.GetComponent<RectTransform>());
        ConfigureWebTrigger(shelfHitbox, WebVideoKind.ShittyGuy, background, ambient, blocker);
        Undo.RecordObject(shelfHitbox, "Disable shelf follow-up");
        shelfHitbox.SetActive(false);
        LinkShelf(repisa.GetComponent<ClickToPlayAnimation>(), shelfHitbox);

        Undo.RecordObject(bats.gameObject, "Rename bat hitbox");
        bats.name = "BatVideoHitbox";
        GetOrAdd<InteractiveCursor>(bats.gameObject);
        ConfigureWebTrigger(bats.gameObject, WebVideoKind.MiVampira, background, ambient, blocker);

        Undo.SetTransformParent(blocker.transform, canvas, "Place input blocker");
        blocker.transform.SetAsLastSibling();
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = face;
        Debug.Log("New room interactions configured. Verify the portrait hitbox over the face and save SampleScene.");
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == name)
            {
                return root;
            }
        }

        throw new InvalidOperationException("Missing scene root: " + name);
    }

    private static Transform RequiredChild(Transform parent, string path)
    {
        var child = parent.Find(path);
        if (child == null)
        {
            throw new InvalidOperationException("Missing scene object: " + path);
        }

        return child;
    }

    private static T RequiredAsset<T>(string path) where T : UnityEngine.Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            throw new InvalidOperationException("Missing asset: " + path);
        }

        return asset;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        var component = target.GetComponent<T>();
        return component != null ? component : Undo.AddComponent<T>(target);
    }

    private static GameObject GetOrCreateUi(Transform parent, string name)
    {
        var existing = parent.Find(name);
        if (existing != null)
        {
            return existing.gameObject;
        }

        var created = new GameObject(name, typeof(RectTransform));
        created.layer = parent.gameObject.layer;
        Undo.RegisterCreatedObjectUndo(created, "Create " + name);
        created.transform.SetParent(parent, false);
        return created;
    }

    private static void Stretch(RectTransform rect)
    {
        Undo.RecordObject(rect, "Stretch UI");
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, .5f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static GameObject CreateBlocker(Transform canvas)
    {
        var blocker = GetOrCreateUi(canvas, "VideoBlocker");
        Stretch(blocker.GetComponent<RectTransform>());
        var image = GetOrAdd<Image>(blocker);
        Undo.RecordObject(image, "Configure video blocker");
        image.color = Color.clear;
        image.raycastTarget = true;
        Undo.RecordObject(blocker, "Disable video blocker");
        blocker.SetActive(false);
        return blocker;
    }

    private static GameObject GetOrCreateHitbox(Transform parent, string name)
    {
        var hitbox = GetOrCreateUi(parent, name);
        var image = GetOrAdd<Image>(hitbox);
        Undo.RecordObject(image, "Configure hitbox");
        image.color = Color.clear;
        image.raycastTarget = true;
        GetOrAdd<InteractiveCursor>(hitbox);
        return hitbox;
    }

    private static GameObject ConfigureVideo(Transform room, string name, string texturePath, VideoClip clip)
    {
        var container = GetOrCreateUi(room, name);
        Stretch(container.GetComponent<RectTransform>());
        container.transform.SetAsLastSibling();
        var texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(texturePath);
        if (texture == null)
        {
            texture = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32);
            texture.name = System.IO.Path.GetFileNameWithoutExtension(texturePath);
            AssetDatabase.CreateAsset(texture, texturePath);
        }

        var player = GetOrAdd<VideoPlayer>(container);
        Undo.RecordObject(player, "Configure video player");
        player.source = VideoSource.VideoClip;
        player.clip = clip;
        player.playOnAwake = false;
        player.isLooping = false;
        player.waitForFirstFrame = true;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = texture;
        player.aspectRatio = VideoAspectRatio.FitInside;
        player.audioOutputMode = VideoAudioOutputMode.Direct;

        var visual = GetOrCreateUi(container.transform, "Sequence");
        Stretch(visual.GetComponent<RectTransform>());
        var image = GetOrAdd<RawImage>(visual);
        Undo.RecordObject(image, "Configure video image");
        image.texture = texture;
        image.raycastTarget = false;
        Undo.RecordObject(visual, "Hide video until played");
        visual.SetActive(false);
        return container;
    }

    private static void ConfigureSequence(GameObject hitbox, GameObject container,
        VideoPlayer background, AudioSource ambient, GameObject blocker, string path)
    {
        var sequence = GetOrAdd<FullscreenVideoSequence>(hitbox);
        var settings = new SerializedObject(sequence);
        settings.FindProperty("backgroundVideoPlayer").objectReferenceValue = background;
        settings.FindProperty("sequenceVideoPlayer").objectReferenceValue = container.GetComponent<VideoPlayer>();
        settings.FindProperty("sequenceVisual").objectReferenceValue = container.transform.Find("Sequence").gameObject;
        settings.FindProperty("webGlSequenceVideoPath").stringValue = path;
        settings.FindProperty("ambientAudioSource").objectReferenceValue = ambient;
        settings.FindProperty("interactionBlocker").objectReferenceValue = blocker;
        settings.ApplyModifiedProperties();
    }

    private static void ConfigureWebTrigger(GameObject hitbox, WebVideoKind video,
        VideoPlayer background, AudioSource ambient, GameObject blocker)
    {
        var trigger = GetOrAdd<OpenWebVideo>(hitbox);
        var settings = new SerializedObject(trigger);
        settings.FindProperty("video").enumValueIndex = (int)video;
        settings.FindProperty("ambientAudioSource").objectReferenceValue = ambient;
        settings.FindProperty("backgroundVideoPlayer").objectReferenceValue = background;
        settings.FindProperty("interactionBlocker").objectReferenceValue = blocker;
        settings.ApplyModifiedProperties();
    }

    private static void CopyRect(RectTransform source, RectTransform target)
    {
        Undo.RecordObject(target, "Match shelf hitbox");
        target.anchorMin = source.anchorMin;
        target.anchorMax = source.anchorMax;
        target.pivot = source.pivot;
        target.anchoredPosition3D = source.anchoredPosition3D;
        target.sizeDelta = source.sizeDelta;
        target.localRotation = source.localRotation;
        target.localScale = source.localScale;
    }

    private static void LinkShelf(ClickToPlayAnimation original, GameObject followUp)
    {
        Undo.RecordObject(original, "Link shelf follow-up interaction");
        var field = typeof(ClickToPlayAnimation).GetField("onInteractionConsumed",
            BindingFlags.Instance | BindingFlags.NonPublic);
        var consumed = (UnityEvent)field.GetValue(original);
        if (consumed == null)
        {
            consumed = new UnityEvent();
            field.SetValue(original, consumed);
        }

        for (var index = 0; index < consumed.GetPersistentEventCount(); index++)
        {
            if (consumed.GetPersistentTarget(index) == followUp &&
                consumed.GetPersistentMethodName(index) == nameof(GameObject.SetActive))
            {
                return;
            }
        }

        UnityEventTools.AddBoolPersistentListener(consumed, followUp.SetActive, true);
        EditorUtility.SetDirty(original);
    }
}
