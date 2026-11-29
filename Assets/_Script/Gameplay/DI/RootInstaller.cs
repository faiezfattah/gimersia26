using Reflex.Core;
using UnityEngine;

namespace Gimersia.Gameplay.DI {
    public class RootInstaller : MonoBehaviour, IInstaller {
        public void InstallBindings(ContainerBuilder builder)
        {
            Cursor.visible = false;
        }
    }
}