using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "PreviousFish", menuName = "Scriptable Objects/PreviousFish")]
public class PreviousFish : ScriptableObject
{
    public List<FishData> lastFishCaught;
}
