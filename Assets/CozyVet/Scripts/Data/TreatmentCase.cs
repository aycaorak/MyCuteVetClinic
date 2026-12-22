using System;
using UnityEngine;

namespace CozyVet
{
    /// <summary>Tek bir hastalık / bakım. Yeni hastalık eklemek için: Create > Cozy Vet > Hastalık.</summary>
    [CreateAssetMenu(menuName = "Cozy Vet/Hastalık", fileName = "YeniHastalik")]
    public class TreatmentCase : ScriptableObject
    {
        public string title;
        [TextArea] public string ownerHint;
        [TextArea] public string wrongText;
        [Tooltip("Doğru araç. Bu aracın mini oyunu varsa o açılır.")]
        public ToolType tool;
        [TextArea] public string successText;
        [Tooltip("Bu rahatsızlık hangi hayvanlarda görülebilir?")]
        public Species[] allowedSpecies;

        public bool Allows(Species s) => Array.IndexOf(allowedSpecies, s) >= 0;
    }
}