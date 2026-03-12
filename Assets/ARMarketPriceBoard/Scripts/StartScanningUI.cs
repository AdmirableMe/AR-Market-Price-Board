using UnityEngine;

public class StartScanningUI : MonoBehaviour
{
    public GameObject startPanel;

    public void BeginScanning()
    {
        startPanel.SetActive(false); // Just hide the Start Panel
    }
}
