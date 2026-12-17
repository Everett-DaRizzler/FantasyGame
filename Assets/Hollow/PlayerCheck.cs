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
    [DefaultExecutionOrder(6000)]
    public sealed class PlayerCheck : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Check()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-embermere-smoke") >= 0 &&
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Embermere")
                new GameObject("Player check").AddComponent<PlayerCheck>();
        }

        bool capture;
        // Headless players do not run the usual camera passes. Submit after
        // Woodland and Atmosphere, when instance lists and camera poses are ready.
        void LateUpdate(){
            if(!capture)return;
            capture=false;
            var mirror=GameObject.Find("Lake mirror")?.GetComponent<Camera>();
            if(mirror&&mirror.enabled)mirror.Render();
            Camera.main.Render();
        }
        Keyboard keys;
        Mouse pointer;
        IEnumerator Visit(Folio hud,int index){
            yield return Press(Key.M);
            var mouse=new MouseState {position=hud.MapLabel(index)};
            InputSystem.QueueStateEvent(pointer,mouse);
            yield return null;
            InputSystem.QueueStateEvent(pointer,mouse.WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(pointer,mouse);
            yield return null;
        }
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
            hero.ExternalInput=false;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            keys=InputSystem.AddDevice<Keyboard>();
            keys.MakeCurrent();
            pointer=InputSystem.AddDevice<Mouse>();
            pointer.MakeCurrent();
            // Batch-mode has no window framebuffer. Use the same camera with
            // a texture target so the smoke run still exercises the actual shaders.
            var view=Camera.main;
            RenderTexture target=null;
            if(Application.isBatchMode){
                target=new RenderTexture(1440,810,24);
                view.targetTexture=target;
                view.aspect=1440f/810;
            }
            bool valid=true;
            for(int i=0;i<2;i++)
            {
                if(i==1)yield return Press(Key.R);
                yield return new WaitForSecondsRealtime(4.6f);
                valid &= (weather.Wet>.99f)==(i==1);
                string file=Path.Combine(Application.persistentDataPath,"Embermere-"+Guid.NewGuid().ToString("N")+".png");
                if(target){
                    capture=true;
                    yield return null;
                    var old=RenderTexture.active;
                    RenderTexture.active=target;
                    var rgb=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                    rgb.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                    rgb.Apply();
                    float light=0;
                    for(int y=0;y<rgb.height;y+=32)
                    for(int x=0;x<rgb.width;x+=32)
                        light=Mathf.Max(light,rgb.GetPixel(x,y).grayscale);
                    valid &= light>.04f;
                    Debug.Log("EMBERMERE CAMERA peak="+light);
                    File.WriteAllBytes(file,rgb.EncodeToPNG());
                    RenderTexture.active=old;
                    Destroy(rgb);
                }else ScreenCapture.CaptureScreenshot(file);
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
            // Check the raw HDR buffer before Stop NaNs and bloom. An LDR screenshot
            // silently discards the invalid values that caused the Bell Lane flashes.
            if(target){
                yield return Visit(hud,2);
                yield return new WaitForSecondsRealtime(.55f);
                var data=view.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                bool post=data.renderPostProcessing,filter=data.stopNaN;
                valid &= post && filter;
                var hdr=new RenderTexture(1440,1000,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
                var raw=new Texture2D(hdr.width,hdr.height,TextureFormat.RGBAFloat,false,true);
                float aspect=view.aspect;
                view.targetTexture=hdr;
                view.aspect=(float)hdr.width/hdr.height;
                data.renderPostProcessing=false;
                data.stopNaN=false;
                capture=true;
                yield return null;
                var old=RenderTexture.active;
                RenderTexture.active=hdr;
                raw.ReadPixels(new Rect(0,0,hdr.width,hdr.height),0,0,false);
                RenderTexture.active=old;
                data.stopNaN=filter;
                data.renderPostProcessing=post;
                view.targetTexture=target;
                view.aspect=aspect;
                int invalid=0;
                float brightest=0;
                var pixels=raw.GetRawTextureData<Color>();
                for(int j=0;j<pixels.Length;j++){
                    var px=pixels[j];
                    float sum=px.r+px.g+px.b;
                    if(float.IsNaN(sum)||float.IsInfinity(sum))invalid++;
                    else brightest=Mathf.Max(brightest,sum);
                }
                valid &= invalid==0 && brightest>.1f && Journey.Region(hero.transform.position)==Journey.Names[2];
                Debug.Log("EMBERMERE HDR Bell Lane invalid="+invalid+" peakRGB="+brightest);
                Destroy(raw);
                hdr.Release();
                Destroy(hdr);
            }
            yield return Visit(hud,9);
            yield return new WaitForSecondsRealtime(.7f);
            bool onQuay=hero.Grounded && Journey.Region(hero.transform.position)==Journey.Names[9];
            valid &= onQuay;
            Debug.Log("EMBERMERE CANAL "+onQuay);
            yield return Visit(hud,1);
            yield return new WaitForSecondsRealtime(.65f);
            bool onPier=hero.transform.position.x>6 && hero.transform.position.x<12 && hero.Grounded;
            valid &= onPier;
            yield return Press(Key.N);
            yield return new WaitForSecondsRealtime(4);
            valid &= Weather.Night>.95f;
            yield return Visit(hud,7);
            yield return new WaitForSecondsRealtime(.7f);
            valid &= hero.transform.position.y>410 && hero.Grounded;
            Debug.Log("EMBERMERE TRAVEL dock="+onPier+" dark="+Weather.Night+" height="+hero.transform.position.y);
            if(target){ view.targetTexture=null;target.Release();Destroy(target); }
            valid &= !hud.MapOpen && Time.timeScale>0;
            InputSystem.RemoveDevice(pointer);
            InputSystem.RemoveDevice(keys);
            Debug.Log("EMBERMERE TEST "+valid+" movement="+traveled+" rain="+weather.Wet);
            Application.Quit(valid?0:1);
        }
    }
}
#endif
