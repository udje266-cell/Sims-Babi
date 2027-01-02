// Exécute un « téléphone » d'après un petit script lu sur l'entrée standard, une commande par ligne :
//   toucher <texte d'un bouton> | nom <prénom> | code <6 chiffres> | maison <x> <z> [hauteur] | marcher <x> <z> | joueur <prénom> | dire <texte> | attendre <s> | tourner <pixels> | point <x> <y> | image <fichier>
//   vue <commune> <x> <y> <direction> <hauteur> <distance> : montre une rue sans serveur, vue comme un joueur placé là
// Usage : dotnet run -- <dossier Resources> <adresse du serveur>, ou « ecrans » (voir Ecrans.cs)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using SimsBabi.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

UnityEngine.Resources.Folder = args[0];
if (args.Length > 2) Screen.width = int.Parse(args[2]);
// « pc » : comme sur un ordinateur, en 16:9.
if (args.Length > 4 && args[4] == "pc") (Desk.IsOn, Screen.height) = (true, Screen.width * 9 / 16);
var camera = new GameObject("Caméra").AddComponent<Camera>();
var sun = new GameObject("Soleil").AddComponent<Light>();
var host = new GameObject("Jeu");
var manager = new GameManager { gameObject = host };
host.Components.Add(manager);
void Set(string field, object value) => typeof(GameManager).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(manager, value);
Set("baseMaterial", new Material());
Set("gameCamera", camera);
Set("sun", sun);
Set("serverAddress", args[1]);
MethodInfo Method(string name) => typeof(GameManager).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance);
Method("Awake").Invoke(manager, null);
if (args[1] == "ecrans")
{
    Ecrans.Draw(manager, host, args[3], Ordered, file => Save(file, false));
    Environment.Exit(0);
}
MethodInfo update = Method("Update");

// Comme dans Unity, la suite d'un « await » revient sur le fil du jeu.
var main = new MainThread();
SynchronizationContext.SetSynchronizationContext(main);

const float Step = 1f / 60f;
var watch = Stopwatch.StartNew();
void Frame()
{
    while (watch.Elapsed.TotalSeconds < Time.unscaledTime + Step) Thread.Sleep(1);
    Time.deltaTime = Time.unscaledDeltaTime = (float)watch.Elapsed.TotalSeconds - Time.unscaledTime;
    Time.unscaledTime = (float)watch.Elapsed.TotalSeconds;
    main.Run();
    update.Invoke(manager, null);
}
void Wait(float seconds)
{
    float end = Time.unscaledTime + seconds;
    do Frame(); while (Time.unscaledTime < end);
}

IEnumerable<GameObject> Ordered(Transform t)
{
    if (!t.gameObject.activeSelf) yield break;
    yield return t.gameObject;
    foreach (Transform child in t.Children)
        foreach (GameObject go in Ordered(child)) yield return go;
}

// Un doigt posé puis levé : le geste passe par le même code que sur téléphone.
void Tap(Vector2 screen)
{
    Vector2 p = screen * (Ui.Height / Screen.height);
    GameObject top = Ordered(host.transform).LastOrDefault(go => go.GetComponent<Graphic>() is { raycastTarget: true } g && g.rectTransform.World.Contains(p));
    var touch = Touchscreen.current.touches[0];
    touch.position.Value = screen;
    touch.press.isPressed = true;
    Frame(); Frame();
    touch.press.isPressed = false;
    Frame();
    for (Transform t = top?.transform; t is not null; t = t.parent)
        if (t.GetComponent<Button>() is { } button)
        {
            if (button.interactable) button.onClick.Handlers();
            break;
        }
        else if (t.gameObject.Components.OfType<IPointerDownHandler>().FirstOrDefault() is { } slider)
        {
            slider.OnPointerDown(new PointerEventData(EventSystem.current) { position = screen });
            break;
        }
        else if (t.gameObject.Components.OfType<IPointerClickHandler>().FirstOrDefault() is { } clickable)
        {
            clickable.OnPointerClick(new PointerEventData(EventSystem.current) { position = screen });
            break;
        }
    Frame();
}

IEnumerable<InputField> Fields() => Ordered(host.transform).Select(g => g.GetComponent<InputField>()).Where(f => f != null);

void TapButton(string label)
{
    GameObject text = Ordered(host.transform).LastOrDefault(go => go.GetComponent<Text>()?.text == label) ?? throw new Exception($"Bouton introuvable : {label}");
    UnityEngine.Rect r = ((RectTransform)text.transform).World;
    Tap(new Vector2(r.x + r.width / 2, r.y + r.height / 2) * (Screen.height / Ui.Height));
}

void TapWorld(Vector3 point)
{
    Vector3 s = camera.WorldToScreenPoint(point);
    if (s.z < 0 || s.x < 0 || s.x > Screen.width || s.y < 0 || s.y > Screen.height) throw new Exception("Point hors de l'écran");
    Tap(new Vector2(s.x, s.y));
}

// Un personnage, dans la pose de repos de son squelette : une pièce par matériau.
void AddBody(List<object> objects, SkinnedMeshRenderer body)
{
    (Vector3[] vertices, Vector3[] normals) = body.Bake();
    Material[] materials = body.sharedMaterials;
    for (int i = 0; i < materials.Length; i++)
        objects.Add(new
        {
            model = (string)null, skin = materials[i].mainTexture?.Skin, position = new float[3], rotation = new[] { 0f, 0f, 0f, 1f },
            vertices = vertices.SelectMany(v => new[] { v.x, v.y, v.z }), normals = normals.SelectMany(v => new[] { v.x, v.y, v.z }),
            uvs = body.sharedMesh.U.SelectMany(v => new[] { v.x, v.y }), triangles = body.sharedMesh.Parts[i],
            color = materials[i].color.Array, texture = materials[i].mainTexture?.name
        });
}

/// <param name="withScene">Faux : seulement l'interface.</param>
void Save(string file, bool withScene = true)
{
    var objects = new List<object>();
    var hidden = new HashSet<Renderer>();
    foreach (LODGroup group in host.GetComponentsInChildren<LODGroup>())
    {
        Renderer[] visible = group.Visible(camera.transform.position, camera.fieldOfView);
        foreach (LOD level in group.Levels) hidden.UnionWith(level.renderers.Except(visible));
    }
    foreach (GameObject go in withScene ? Ordered(host.transform) : Array.Empty<GameObject>())
    {
        if (go.GetComponent<SkinnedMeshRenderer>() is { } body && !hidden.Contains(body)) AddBody(objects, body);
        if (go.GetComponent<MeshRenderer>() is not { } renderer || hidden.Contains(renderer)) continue;
        Vector3 p = go.transform.position;
        Quaternion q = go.transform.rotation;
        Mesh mesh = go.GetComponent<MeshFilter>()?.sharedMesh;
        ClipPlayer clip = ClipPlayer.All.Find(c => c.Body == go.transform);
        objects.Add(new
        {
            model = go.Model, skin = renderer.sharedMaterial.mainTexture?.Skin, position = new[] { p.x, p.y, p.z }, rotation = new[] { q.x, q.y, q.z, q.w }, clip = clip?.Clip, time = clip?.Seconds,
            colors = go.Model == null ? null : renderer.sharedMaterials.Where(m => m.Changed).GroupBy(m => m.name).ToDictionary(g => g.Key, g => g.First().color.Array),
            vertices = mesh?.V.SelectMany(v => new[] { v.x, v.y, v.z }), normals = mesh?.N.SelectMany(v => new[] { v.x, v.y, v.z }),
            uvs = mesh?.U.SelectMany(v => new[] { v.x, v.y }), triangles = mesh?.T,
            color = go.Model == null ? renderer.sharedMaterial.color.Array : null, texture = go.Model == null ? renderer.sharedMaterial.mainTexture?.name : null
        });
    }
    var ui = new List<object>();
    foreach (GameObject go in Ordered(host.transform))
    {
        // Le portrait est une photo prise dans le jeu : l'aperçu ne sait pas la prendre. Celle d'une entreprise garde son nom, pour être dessinée à part (Ecrans.Buildings).
        string photo = (go.GetComponent<Graphic>() as RawImage)?.texture?.name;
        bool isEmoji = photo == "emojis_planche";
        if (isEmoji) photo = $"emoji|{Mathf.RoundToInt(((RawImage)go.GetComponent<Graphic>()).uvRect.x * 2048f / 40f) + 51 * (Mathf.RoundToInt((1f - ((RawImage)go.GetComponent<Graphic>()).uvRect.y) * 2048f / 40f) - 1)}";
        if (go.GetComponent<Graphic>() is not { } graphic || graphic is EmojiLayer || graphic is RawImage && photo?.Contains('|') != true) continue;
        if (photo != null && !isEmoji) Ecrans.Photos.Add(photo);
        UnityEngine.Rect r = graphic.rectTransform.World;
        var image = graphic as Image;
        var text = graphic as Text;
        VertexHelper shape = (graphic as MaskableGraphic)?.Draw();
        // Une forme se dessine autour du pivot de son cadre.
        Vector2 pivot = graphic.rectTransform.pivot, origin = new Vector2(r.x + r.width * pivot.x, r.y + r.height * pivot.y);
        Transform mask = go.transform.parent;
        while (mask is not null && mask.GetComponent<RectMask2D>() is null) mask = mask.parent;
        UnityEngine.Rect? clip = (mask as RectTransform)?.World;
        ui.Add(new
        {
            x = r.x, y = Ui.Height - r.y - r.height, w = r.width, h = r.height, color = graphic.color.Array, sprite = image?.sprite?.name, photo,
            fill = image?.type == Image.Type.Filled ? image.fillAmount : 1f, corner = image?.type == Image.Type.Sliced ? 48f / image.pixelsPerUnitMultiplier : 0f, keep = image?.preserveAspect, text = text?.text, emojis = (text as EmojiText)?.Shown, fit = text?.resizeTextForBestFit == true ? text.resizeTextMinSize : 0, font = text?.font?.name, size = text?.fontSize, align = text?.alignment.ToString(),
            clip = clip is { } c ? new[] { c.x, Ui.Height - c.yMax, c.width, c.height } : null,
            points = shape?.Points.SelectMany(p => new[] { origin.x + p.x, Ui.Height - origin.y - p.y }), tints = shape?.Colors.Select(c => c.Array), triangles = shape?.Triangles
        });
    }
    Vector3 eye = camera.transform.position, look = camera.transform.forward, light = sun.transform.forward;
    File.WriteAllText(file, JsonSerializer.Serialize(new
    {
        width = Screen.width, height = Screen.height, tall = Ui.Height, fov = camera.fieldOfView, eye = new[] { eye.x, eye.y, eye.z }, look = new[] { look.x, look.y, look.z },
        light = new[] { light.x, light.y, light.z }, lightColor = sun.color.Array, lightIntensity = sun.intensity, sky = RenderSettings.fogColor.Array,
        ambientSky = RenderSettings.ambientSkyColor.Array, ambientGround = RenderSettings.ambientGroundColor.Array,
        fog = new[] { RenderSettings.fogStartDistance, RenderSettings.fogEndDistance }, objects, ui
    }));
}

for (string line = Console.ReadLine(); line != null; line = Console.ReadLine())
{
    string[] parts = line.Split(' ', 2);
    string rest = parts.Length > 1 ? parts[1] : "";
    float[] Numbers() => rest.Split(' ').Select(n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    switch (parts[0])
    {
        case "toucher": TapButton(rest); break;
        case "maison": TapWorld(new Vector3(Numbers()[0], Numbers().ElementAtOrDefault(2), Numbers()[1])); break;
        case "nom": Fields().First().text = rest; break;
        case "code": Fields().Last().text = rest; break;
        case "marcher": TapWorld(new Vector3(Numbers()[0], 0f, Numbers()[1])); break;
        case "joueur": TapWorld(host.transform.Children.Select(c => c.GetComponent<AvatarView>()).First(a => a?.Player.Name == rest).transform.position + Vector3.up); break;
        case "dire":
            Ordered(host.transform).Select(g => g.GetComponent<InputField>()).First(f => f != null).text = rest;
            GameObject send = Ordered(host.transform).First(g => g.GetComponent<Image>()?.sprite?.name == "suivant");
            UnityEngine.Rect r = ((RectTransform)send.transform).World;
            Tap(new Vector2(r.x + r.width / 2, r.y + r.height / 2) * (Screen.height / Ui.Height));
            break;
        case "point": Tap(new Vector2(Numbers()[0], Numbers()[1])); break;
        case "attendre": Wait(Numbers()[0]); break;
        case "tourner":
            var touch = Touchscreen.current.touches[0];
            touch.position.Value = new Vector2(800, 500);
            touch.press.isPressed = true;
            Frame();
            for (int i = 0; i < 20; i++) { touch.position.Value += new Vector2(Numbers()[0] / 20f, 0f); Frame(); }
            touch.press.isPressed = false;
            Frame();
            break;
        case "vue":
            string[] view = rest.Split(' ');
            float V(int i) => float.Parse(view[i], System.Globalization.CultureInfo.InvariantCulture);
            host.transform.Children.First(c => c.gameObject.name == "Interface").gameObject.SetActive(false);
            foreach (Transform child in host.transform.Children.Where(c => c.gameObject.name == "Personnage")) child.localPosition = new Vector3(V(1), 0f, V(2));
            Method("ShowStreet").Invoke(manager, new object[] { view[0] });
            var rig = (CameraRig)typeof(GameManager).GetField("cameraRig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(manager);
            rig.LookAt(new Vector3(V(1), 0f, V(2)), V(3), V(4), V(5));
            Method("SetDaylight").Invoke(manager, new object[] { 10f });
            Frame();
            break;
        case "evenement":
            ((Sheet)typeof(GameManager).GetField("sheet", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(manager)).ShowEvent(SimsBabi.Core.LifeEvents.Find(rest));
            break;
        case "image": Save(rest); break;
        default: throw new Exception($"Commande inconnue : {line}");
    }
    Console.WriteLine("ok " + line);
}
Environment.Exit(0);

sealed class MainThread : SynchronizationContext
{
    readonly System.Collections.Concurrent.ConcurrentQueue<Action> work = new();
    public override void Post(SendOrPostCallback callback, object state) => work.Enqueue(() => callback(state));
    public void Run() { while (work.TryDequeue(out Action action)) action(); }
}
