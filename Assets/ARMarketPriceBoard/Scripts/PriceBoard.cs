using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Networking;

public class PriceBoard : MonoBehaviour
{
    [System.Serializable]
    public class Record
    {
        public string state;
        public string district;
        public string market;
        public string commodity;
        public string variety;
        public string arrival_date;
        public string min_price;
        public string max_price;
        public string modal_price;
    }

    [System.Serializable]
    public class RecordList
    {
        public List<Record> records;
    }

    [Header("UI References")]
    public GameObject rowPrefab;
    public Transform contentPanel;
    public TMP_InputField searchInputField;

    [Header("API Settings")]
    public string apiUrl =
        "https://api.data.gov.in/resource/9ef84268-d588-465a-a308-a864a43d0070?api-key=579b464db66ec23bdd00000108161bef6644490173aa7d8de7f8771e&format=json&limit=10";

    private List<Record> fullRecordList = new List<Record>();

    private bool dataLoaded = false;
    private bool isPopulating = false;

    void Start()
    {
        StartCoroutine(LoadDataFromAPI());

        if (searchInputField != null)
            searchInputField.onValueChanged.AddListener(OnSearchChanged);
    }

    IEnumerator LoadDataFromAPI()
    {
        using (UnityWebRequest www = UnityWebRequest.Get(apiUrl))
        {
            yield return www.SendWebRequest();

            if (!this) yield break; // ⬅ Prevent update after object destroyed

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("API Error: " + www.error);
                yield break;
            }

            string json = www.downloadHandler.text;
            Debug.Log("Received JSON: " + json);

            int startIndex = json.IndexOf("\"records\":");
            if (startIndex == -1)
            {
                Debug.LogError("No 'records' field found!");
                yield break;
            }

            int arrayStart = json.IndexOf('[', startIndex);
            int arrayEnd = json.IndexOf(']', arrayStart) + 1;
            string arrayJson = json.Substring(arrayStart, arrayEnd - arrayStart);

            string wrappedJson = "{\"records\":" + arrayJson + "}";

            RecordList data = JsonUtility.FromJson<RecordList>(wrappedJson);
            if (data == null || data.records == null)
            {
                Debug.LogError("Parsing failed!");
                yield break;
            }

            fullRecordList = data.records;
            dataLoaded = true;

            PopulateRows(fullRecordList);
        }
    }

    void OnSearchChanged(string searchText)
    {
        if (!dataLoaded || isPopulating) return; // ⬅ Block search until data ready

        if (string.IsNullOrWhiteSpace(searchText))
        {
            PopulateRows(fullRecordList);
            return;
        }

        string filter = searchText.Trim().ToLower();

        var filtered = fullRecordList.FindAll(record =>
            (!string.IsNullOrEmpty(record.commodity) &&
             record.commodity.ToLower().Contains(filter)) ||
            (!string.IsNullOrEmpty(record.market) &&
             record.market.ToLower().Contains(filter))
        );

        PopulateRows(filtered);
    }

    void PopulateRows(List<Record> records)
    {
        // 1. Safety Checks
        if (this == null || contentPanel == null || rowPrefab == null) return;

        isPopulating = true;

        // 2. Collect items to destroy
        // We use a separate list to avoid confusing Unity's loop
        List<GameObject> itemsToDestroy = new List<GameObject>();

        foreach (Transform child in contentPanel)
        {
            // CRITICAL FIX: Check if this child is actually our Prefab/Template!
            if (child.gameObject == rowPrefab)
            {
                // If it is the template, don't destroy it. Just hide it.
                child.gameObject.SetActive(false);
                continue; 
            }

            itemsToDestroy.Add(child.gameObject);
        }

        // 3. Destroy the old items safely
        foreach (GameObject item in itemsToDestroy)
        {
            // Detach from parent first to stop Layout Group calculations immediately
            item.transform.SetParent(null); 
            Destroy(item);
        }

        // 4. Create new rows
        foreach (var record in records)
        {
            // Safety check in case object was destroyed mid-loop
            if (this == null) break; 

            GameObject row = Instantiate(rowPrefab, contentPanel);
            
            // Ensure the new row is visible (in case the prefab was hidden)
            row.SetActive(true); 

            TMP_Text[] texts = row.GetComponentsInChildren<TMP_Text>();
            if (texts.Length >= 3)
            {
                texts[0].text = record.commodity;
                texts[1].text = record.market;
                texts[2].text = "₹" + record.modal_price;
            }
        }

        isPopulating = false;
    }
}
