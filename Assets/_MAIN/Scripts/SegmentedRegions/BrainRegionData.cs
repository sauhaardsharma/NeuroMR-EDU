using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class BrainRegionPanelSet
{
    public string regionName;
    public SegmentedBrainRegion region;

    [Header("Panels inside Region Panels → [RegionName]")]
    public GameObject mainPanel;        // the MainPanel child
    public GameObject functionPanel;
    public GameObject locationPanel;
    public GameObject connectionsPanel;
    public GameObject bloodSupplyPanel;
    public GameObject clinicalPanel;
    public GameObject keyFactsPanel;
}