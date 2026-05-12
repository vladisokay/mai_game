using UnityEngine;

namespace MaiGame
{
    public sealed class PrototypeSceneBootstrap : MonoBehaviour
    {
        [SerializeField] private Transform systemsRoot;
        [SerializeField] private Transform levelRoot;
        [SerializeField] private Transform spawnRoot;
        [SerializeField] private Transform uiRoot;
        [SerializeField] private Transform playerSpawn;

        public Transform SystemsRoot => systemsRoot;
        public Transform LevelRoot => levelRoot;
        public Transform SpawnRoot => spawnRoot;
        public Transform UIRoot => uiRoot;
        public Transform PlayerSpawn => playerSpawn;

        private void OnValidate()
        {
            if (playerSpawn != null)
            {
                var playerLayer = LayerMask.NameToLayer(GameLayers.Player);
                if (playerLayer >= 0)
                {
                    playerSpawn.gameObject.layer = playerLayer;
                }
            }
        }
    }
}

