using UnityEngine;

[System.Serializable]
public class PCGProp
{
    public string name;
    public GameObject prefab;
    public float weight = 1f;
    // Setengah ukuran collider (sudah termasuk skala prefab), dipakai cek overlap sebelum spawn.
    public Vector3 halfExtents = Vector3.one * 0.5f;
}

[System.Serializable]
public class PCGTheme
{
    public string name;
    public int roomNumber;
    public PCGProp[] props;
}

// Daftar prop cover per tema ruangan beserta bobot weighted random-nya.
// Asset-nya ada di Assets/Resources/PCGLibrary.asset dan diisi menu "Capy Conquest/4. Build PCG Props".
[CreateAssetMenu(menuName = "Capy Conquest/PCG Library")]
public class PCGLibrary : ScriptableObject
{
    private static PCGLibrary instance;

    public static PCGLibrary I
    {
        get
        {
            if (instance == null)
                instance = Resources.Load<PCGLibrary>("PCGLibrary");
            return instance;
        }
    }

    public PCGTheme[] themes;

    public PCGTheme ForRoom(int roomNumber)
    {
        if (themes == null)
            return null;
        foreach (PCGTheme t in themes)
        {
            if (t != null && t.roomNumber == roomNumber)
                return t;
        }
        return null;
    }
}
