#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hollow
{
    // Opt-in smoke test for the Windows build. Only the active game framebuffer
    // is captured. No virtual device or screenshot is created on normal launches.
    public sealed class PlayerCheck : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Check()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-embermere-smoke") >= 0 &&
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Embermere")
                new GameObject("Player check").AddComponent<PlayerCheck>();
        }

        Keyboard keys;
        IEnumerator Press(Key key,float seconds=.12f)
        {
            InputSystem.QueueStateEvent(keys,new KeyboardState(key));
            yield return new WaitForSecondsRealtime(seconds);
            InputSystem.QueueStateEvent(keys,new KeyboardState());
            yield return null;
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;
            yield return new WaitForSecondsRealtime(.8f);
            var hero=FindAnyObjectByType<Traveler>();
            var weather=FindAnyObjectByType<Weather>();
            var hud=FindAnyObjectByType<Folio>();
            if(!hero || !weather || !hud){ Application.Quit(1); yield break; }
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            hero.ExternalInput=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            keys=InputSystem.AddDevice<Keyboard>();
            keys.MakeCurrent();
            bool valid=true;
            for(int i=0;i<2;i++)
            {
                if(i==1)yield return Press(Key.R);
                yield return new WaitForSecondsRealtime(4.6f);
                valid &= (weather.Wet>.99f)==(i==1);
                string file=Path.Combine(Application.persistentDataPath,"Embermere-"+Guid.NewGuid().ToString("N")+".png");
                ScreenCapture.CaptureScreenshot(file);
                yield return new WaitForSecondsRealtime(.7f);
                valid &= File.Exists(file);
                Debug.Log("EMBERMERE CAPTURE "+file);
            }
            yield return Press(Key.Escape);valid &= hud.paused;
            yield return Press(Key.Escape);valid &= !hud.paused;
            hero.ExternalInput=false;
            var start=hero.transform.position;
            yield return Press(Key.W,.75f);
            float traveled=Vector3.Distance(start,hero.transform.position);
            valid &= traveled>1;
            InputSystem.RemoveDevice(keys);
            Debug.Log("EMBERMERE TEST "+valid+" movement="+traveled+" rain="+weather.Wet);
            Application.Quit(valid?0:1);
        }
    }
}
#endif
