using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static CapyEditorUtil;

// Menu "Capy Conquest/4. Build PCG Props": membuat prefab cover per tema ruangan
// (memakai art yang sama dengan dekor ruangan) dan mengisi Assets/Resources/PCGLibrary.asset.
public static class CapyPCGBuilder
{
    public const string Folder = "Assets/Prefabs/PCG";
    public const string LibraryPath = "Assets/Resources/PCGLibrary.asset";

    [MenuItem("Capy Conquest/4. Build PCG Props")]
    public static void Build()
    {
        GameDatabase db = CapyPrefabBuilder.LoadOrCreateDatabase();
        Texture2D stone = AssetDatabase.LoadAssetAtPath<Texture2D>(CapyTextures.TexFolder + "/StoneBlock.png");
        CapyArt.Init(stone, db.softCircle);
        EnsureFolder("Assets/Prefabs");
        EnsureFolder(Folder);
        EnsureFolder("Assets/Resources");
        Random.InitState(11);

        PCGLibrary lib = AssetDatabase.LoadAssetAtPath<PCGLibrary>(LibraryPath);
        if (lib == null)
        {
            lib = ScriptableObject.CreateInstance<PCGLibrary>();
            AssetDatabase.CreateAsset(lib, LibraryPath);
        }

        lib.themes = new[]
        {
            Theme("Garden", 1,
                Prop("Bush", 3f, () => CapyArt.Bush(null, Vector3.zero, 1f, true)),
                Prop("Rock", 2f, () => CapyArt.Rock(null, Vector3.zero, 0.95f, true)),
                Prop("Mushroom", 2f, () => CapyArt.Mushroom(null, Vector3.zero, 1.3f, true))),
            Theme("Barracks", 2,
                Prop("Crate", 3f, () => CapyArt.Crate(null, Vector3.zero, 1.1f, 0f)),
                Prop("Barrel", 2f, () => CapyArt.Barrel(null, Vector3.zero)),
                Prop("Pillar", 1f, () => CapyArt.Pillar(null, Vector3.zero, CapyArt.Stone, CapyArt.StoneDark, 2.6f))),
            Theme("Library", 3,
                Prop("Bookshelf", 2f, () => CapyArt.Bookshelf(null, Vector3.zero, 0f, 2.4f)),
                Prop("CrystalPurple", 1.5f, () => CapyArt.CrystalCluster(null, Vector3.zero, 1f, CapyArt.CrystalPurple, Color.white, false, true)),
                Prop("Crate", 1f, () => CapyArt.Crate(null, Vector3.zero, 1f, 0f))),
            Theme("Cave", 4,
                Prop("Stalagmite", 3f, () => CapyArt.Stalagmite(null, Vector3.zero, 1f)),
                Prop("Rock", 2f, () => CapyArt.Rock(null, Vector3.zero, 1.1f, true)),
                Prop("CrystalCyan", 1f, () => CapyArt.CrystalCluster(null, Vector3.zero, 1f, CapyArt.CrystalCyan, Color.white, false, true))),
            Theme("GoblinMines", 5,
                Prop("Barricade", 3f, () => CapyArt.ImportedObjProp("Prop_GoblinBarricade", 1.35f, new Vector3(1.7f, 1.35f, 0.85f))),
                Prop("Minecart", 2.5f, () => CapyArt.ImportedObjProp("Prop_Minecart", 1.45f, new Vector3(1.25f, 1.45f, 1.35f))),
                Prop("PowderBarrels", 2.5f, () => CapyArt.ImportedObjProp("Prop_PowderBarrels", 1.05f, new Vector3(1.45f, 1.05f, 1.45f))),
                Prop("MinePillar", 1.5f, () => CapyArt.ImportedObjProp("Prop_MinePillar", 2.2f, new Vector3(0.95f, 2.2f, 0.95f))),
                Prop("GoblinTent", 1f, () => CapyArt.ImportedObjProp("Prop_GoblinTent", 1.55f, new Vector3(1.65f, 1.55f, 1.8f))))
        };

        EditorUtility.SetDirty(lib);
        AssetDatabase.SaveAssets();
        Debug.Log("[CapyBuilder] PCG props dibuat: " + lib.themes.Length + " tema di " + Folder);
    }

    private static PCGTheme Theme(string name, int room, params PCGProp[] props)
    {
        PCGTheme t = new PCGTheme();
        t.name = name;
        t.roomNumber = room;
        t.props = props;
        foreach (PCGProp p in props)
        {
            string path = Folder + "/" + name + "_" + p.name + ".prefab";
            GameObject go = pending[p];
            p.prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }
        pending.Clear();
        return t;
    }

    private static readonly Dictionary<PCGProp, GameObject> pending = new Dictionary<PCGProp, GameObject>();

    private static PCGProp Prop(string name, float weight, System.Func<GameObject> build)
    {
        GameObject go = build();
        go.name = name;
        go.transform.localRotation = Quaternion.identity;
        go.layer = Layers.Obstacle;

        PCGProp p = new PCGProp();
        p.name = name;
        p.weight = weight;
        BoxCollider bc = go.GetComponent<BoxCollider>();
        if (bc != null)
            p.halfExtents = Vector3.Scale(bc.size * 0.5f, go.transform.localScale);
        pending[p] = go;
        return p;
    }
}
