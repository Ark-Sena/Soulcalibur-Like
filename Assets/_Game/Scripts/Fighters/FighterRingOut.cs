using System;
using UnityEngine;

[DisallowMultipleComponent]
public class FighterRingOut : MonoBehaviour
{
    public bool EstSortiDuRing { get; private set; }
    public event Action SortieDuRing;

    public void SignalerChute()
    {
        if (!isActiveAndEnabled || EstSortiDuRing) return;
        EstSortiDuRing = true;
        SortieDuRing?.Invoke();
    }

    public void Reinitialiser() => EstSortiDuRing = false;
    private void OnDisable() => Reinitialiser();
}
