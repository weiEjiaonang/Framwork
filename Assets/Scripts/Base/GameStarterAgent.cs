using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace Base
{
    public class GameStarterAgent : MonoBehaviour
    {
        public Image testImage ;
        protected void Awake()
        {
            if (gameObject.scene.buildIndex != -1)
            DontDestroyOnLoad(gameObject);
        }

        protected IEnumerator Start()
        {
            yield return Startup();
        }

        public IEnumerator Startup()
        {
            var callback = new HotUpdateUICSCallback();
            yield return AssetManager.Initialize(callback);
            if (callback.LastInfo.state == EUpdateState.Error)
            {
                Debug.LogError($"Asset initialize failed: {callback.LastInfo.msg}");
                yield break;
            }

            var assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
            Assembly uiAssembly = null;
            for(int i = 0 ; i < assemblies.Length ; i++)
            {
                if(assemblies[i].GetName().Name == "UI")
                {
                    uiAssembly = assemblies[i];
                }
            }

            if(uiAssembly != null)
            {
                var type = uiAssembly.GetType("UI.GameStarter");
                gameObject.AddComponent(type);
            }

            

            AssetLoadFacade.LoadAssetAsync<Sprite>("Icon/Gun/G_AR_3001_P.png", testImage.gameObject, (path, sprite) =>
            {
                if (testImage != null && sprite != null)
                    testImage.sprite = sprite;
            });

            yield break;
        }
    }
}

