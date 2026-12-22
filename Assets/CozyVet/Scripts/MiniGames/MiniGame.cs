using System.Collections;
using UnityEngine;

namespace CozyVet
{
    /// <summary>
    /// Bütün tedavi mini oyunlarının ortak temeli. Yeni bir tedavi eklemek için bu sınıftan türet,
    /// Run içinde adımları sırayla yaz (sürükle, dokun, bekle...).
    /// </summary>
    public abstract class MiniGame : MonoBehaviour
    {
        [Tooltip("Muayene odasında hangi araç bu mini oyunu açar?")]
        public ToolType tool;

        protected MiniGameStage Stage { get; private set; }
        protected CharacterData Pet { get; private set; }
        protected int Level { get; private set; }

        public IEnumerator Play(MiniGameStage stage, CharacterData pet, int level)
        {
            Stage = stage;
            Pet = pet;
            Level = level;
            return Run();
        }

        /// <summary>Oyunun başından sonuna akışı. Bitince tedavi başarılı sayılır.</summary>
        protected abstract IEnumerator Run();
    }
}