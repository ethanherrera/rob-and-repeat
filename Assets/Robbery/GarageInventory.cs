using UnityEngine;

namespace RobAndRepeat
{
    [System.Serializable]
    public sealed class GarageInventory
    {
        const string Key = "RobAndRepeat.Inventory.v1";
        public Backpack pack = new();
        public Backpack stash = Backpack.Stash();

        [SerializeField] bool spareIssued;

        // Older snapshots have no flag. Retry on the next load if the stash is full.
        GarageInventory WithSpare()
        {
            if (!spareIssued && stash.AddDuffle(0))
            {
                spareIssued = true;
                Save();
            }
            return this;
        }

        public static GarageInventory Load()
        {
            if (PlayerPrefs.HasKey(Key))
            {
                try
                {
                    var data = JsonUtility.FromJson<GarageInventory>(PlayerPrefs.GetString(Key));
                    if (data?.pack?.Valid(false) == true && data.stash?.Valid(true) == true) return data.WithSpare();
                }
                catch (System.ArgumentException) { }
                Debug.LogWarning("Invalid garage inventory. Keeping a backup and restoring the starter bag.");
                PlayerPrefs.SetString(Key + ".backup", PlayerPrefs.GetString(Key));
            }
            var fresh = new GarageInventory();
            fresh.pack.AddDuffle(0);
            return fresh.WithSpare();
        }

        // One snapshot keeps both sides of every transfer together.
        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
