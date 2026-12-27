using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class GameStarter : MonoBehaviour
    {
      

        // Start is called before the first frame update
        void Start()
        {
            var obj = GameObjectExt.InstantiateWrap(new GameObject());
            obj.name = "Hello New Game";
            var transform = this.GetComponent<Transform>();
            print("Hello New Game");
        }

        
    }
}

