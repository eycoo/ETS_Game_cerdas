using UnityEngine;

// MACHINE LEARNING — prediksi kondisi/risiko skill pemain untuk AI Director.
//
//   Gameplay data (1 evaluation window) -> feature extraction -> MLP (7->16->1) / LogReg -> P(struggle)
//
// Model dilatih offline oleh Tools/ml/train_skill_model.py dari dataset yang ditulis
// DDADataset (dda_dataset.csv), dievaluasi ketat dengan 5-Fold Group Cross-Validation per run.
// Bobot disimpan di Assets/Resources/SkillModel.json. Jika file tidak ada / fitur tidak cocok,
// model dianggap tidak tersedia dan AI Director hanya memakai rule (tidak ada nilai karangan).
public static class SkillModel
{
    // Urutan fitur harus sama persis dengan FEATURES di train_skill_model.py.
    public static readonly string[] FeatureNames = { "health", "kill", "damage", "accuracy", "hp_lost", "duration", "difficulty" };

    [System.Serializable]
    public class Data
    {
        public string[] features;
        public float[] mean;
        public float[] std;
        public float[] weights;
        public float bias;
        public int hidden_size;
        public float[] w1;
        public float[] b1;
        public float[] w2;
        public float b2;
        public float high = 0.65f;
        public float low = 0.25f;
        public int samples;
        public int runs;
        public float test_accuracy;
        public float test_auc;
        public float baseline_accuracy;
        public string trained;
    }

    // F8: ML on/off (rule DDA tetap jalan).
    public static bool Enabled = true;
    public static Data Model { get; private set; }
    public static string Status { get; private set; } = "belum dimuat";
    public static bool Available => Model != null;

    private static bool loaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Enabled = true;
        loaded = false;
        Model = null;
        Status = "belum dimuat";
    }

    public static void Load()
    {
        if (loaded)
            return;
        loaded = true;
        TextAsset asset = Resources.Load<TextAsset>("SkillModel");
        if (asset == null)
        {
            Status = "model belum dilatih (Resources/SkillModel.json tidak ada)";
            return;
        }
        Data d;
        try
        {
            d = JsonUtility.FromJson<Data>(asset.text);
        }
        catch (System.Exception ex)
        {
            Status = "SkillModel.json rusak: " + ex.Message;
            return;
        }
        if (d == null || d.features == null || d.features.Length != FeatureNames.Length || d.weights == null || d.weights.Length != FeatureNames.Length
            || d.mean == null || d.mean.Length != FeatureNames.Length || d.std == null || d.std.Length != FeatureNames.Length)
        {
            Status = "SkillModel.json tidak cocok dengan fitur game";
            return;
        }
        for (int i = 0; i < FeatureNames.Length; i++)
        {
            if (d.features[i] != FeatureNames[i])
            {
                Status = "urutan fitur model beda: " + d.features[i] + " != " + FeatureNames[i];
                return;
            }
        }
        Model = d;
        string arch = HasMlp(d) ? string.Format("MLP {0}->{1}->1", FeatureNames.Length, d.hidden_size) : "logreg";
        Status = string.Format("{0} {1} sampel / {2} run, CV acc {3:0.000} (baseline {4:0.000}), AUC {5:0.000}",
            arch, d.samples, d.runs, d.test_accuracy, d.baseline_accuracy, d.test_auc);
    }

    private static bool HasMlp(Data d)
    {
        return d != null && d.hidden_size > 0
            && d.w1 != null && d.w1.Length == FeatureNames.Length * d.hidden_size
            && d.b1 != null && d.b1.Length == d.hidden_size
            && d.w2 != null && d.w2.Length == d.hidden_size;
    }

    public static float[] Features(float health, float kill, float damage, float accuracy, float hpLost, float duration, float difficulty)
    {
        return new[] { health, kill, damage, accuracy, hpLost, duration / AIDirector.MaxWindow, difficulty };
    }

    // P(struggle / butuh adaptasi DDA). -1 jika model tidak tersedia.
    public static float Predict(float[] x)
    {
        Load();
        if (Model == null || x == null || x.Length != FeatureNames.Length)
            return -1f;
        if (HasMlp(Model))
        {
            int d = FeatureNames.Length;
            int h = Model.hidden_size;
            float outZ = Model.b2;
            for (int j = 0; j < h; j++)
            {
                float sum = Model.b1[j];
                for (int i = 0; i < d; i++)
                {
                    float s = Model.std[i] > 1e-6f ? Model.std[i] : 1f;
                    float xn = (x[i] - Model.mean[i]) / s;
                    sum += xn * Model.w1[i * h + j];
                }
                if (sum > 0f)
                    outZ += sum * Model.w2[j];
            }
            return 1f / (1f + Mathf.Exp(-outZ));
        }
        float z = Model.bias;
        for (int i = 0; i < x.Length; i++)
        {
            float s = Model.std[i] > 1e-6f ? Model.std[i] : 1f;
            z += Model.weights[i] * (x[i] - Model.mean[i]) / s;
        }
        return 1f / (1f + Mathf.Exp(-z));
    }
}
