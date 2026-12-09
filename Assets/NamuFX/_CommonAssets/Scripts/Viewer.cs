using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class Viewer : MonoBehaviour
{
    public ParticleSystem[] Particles;
    public int showNum = 0;
    public GameObject ShowPos;
    [Header("UI Elements")]
    public Text _fxNameText;
    public Button _PlayButton;
    public Button _PauseButton;
    public Text _PauseText;

    public float Rotspeed;
    public GameObject _Cam;

    private bool isPaused;
    static bool Pulsar(KeyCode tecla)
    {
        #if ENABLE_INPUT_SYSTEM
        var k=Keyboard.current;if(k==null)return false;
        return tecla==KeyCode.LeftArrow?k.leftArrowKey.wasPressedThisFrame:tecla==KeyCode.RightArrow?k.rightArrowKey.wasPressedThisFrame:tecla==KeyCode.Space&&k.spaceKey.wasPressedThisFrame;
        #else
        return Input.GetKeyDown(tecla);
        #endif
    }
    static bool Clic
    {
        get {
            #if ENABLE_INPUT_SYSTEM
            return Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame;
            #else
            return Input.GetMouseButtonDown(0);
            #endif
        }
    }
    static bool Rotando
    {
        get {
            #if ENABLE_INPUT_SYSTEM
            return Mouse.current!=null&&Mouse.current.rightButton.isPressed;
            #else
            return Input.GetMouseButton(1);
            #endif
        }
    }
    static Vector2 PosicionRaton
    {
        get {
            #if ENABLE_INPUT_SYSTEM
            return Mouse.current!=null?Mouse.current.position.ReadValue():Vector2.zero;
            #else
            return Input.mousePosition;
            #endif
        }
    }
    static Vector2 DeltaRaton
    {
        get {
            #if ENABLE_INPUT_SYSTEM
            return Mouse.current!=null?Mouse.current.delta.ReadValue()*.1f:Vector2.zero;
            #else
            return new Vector2(Input.GetAxis("Mouse X"),Input.GetAxis("Mouse Y"));
            #endif
        }
    }
   
    // Start is called before the first frame update
    void Start()
    {
        for(int i = 0; i < Particles.Length; i++)
        {
            Particles[i].gameObject.SetActive(false);
        }
        isPaused = false;
        _PauseButton.gameObject.SetActive(false);
        _PlayButton.gameObject.SetActive(true);
    }

    // Update is called once per frame
    void Update()
    {
        showNum = Mathf.Clamp(showNum, 0, Particles.Length - 1);

        if (!isPaused)
        {
            _fxNameText.text = Particles[showNum].gameObject.name;
            _PauseText.text = "Pause";
        }
        else
        {
            _fxNameText.text = Particles[showNum].gameObject.name + "-" + "Paused";
            _PauseText.text = "Resume";
        }

        if (Particles[showNum].IsAlive())
        {
            _PauseButton.gameObject.SetActive(true);
            _PlayButton.gameObject.SetActive(false);
        }
        else
        {
            _PauseButton.gameObject.SetActive(false);
            _PlayButton.gameObject.SetActive(true);
        }



        if(Pulsar(KeyCode.LeftArrow))
        {
            Previous();
        }
        if (Pulsar(KeyCode.RightArrow))
        {
            Next();
        }
        if ((Pulsar(KeyCode.Space) && !Particles[showNum].IsAlive()) || (Pulsar(KeyCode.Space) && isPaused))
        {
            PlayFX();
        }
        else if(Pulsar(KeyCode.Space) && Particles[showNum].IsAlive() && !isPaused)
        {
            PauseFX();
        }

        if(Clic)
        {
            Ray ray = _Cam.GetComponent<Camera>().ScreenPointToRay(PosicionRaton);
            RaycastHit hit;
            if(Physics.Raycast(ray, out hit, Mathf.Infinity))
            {
                GameObject spawnFX = Instantiate(Particles[showNum].gameObject, hit.point, Quaternion.FromToRotation(Particles[showNum].transform.up, hit.normal));
                spawnFX.gameObject.SetActive(true);
                spawnFX.GetComponent<ParticleSystem>().Play();

                Destroy(spawnFX, spawnFX.GetComponent<ParticleSystem>().main.duration);
            }
            
        }
        

        //Camera Rotate
        if (Rotando)
        {
            float xRotateMove = DeltaRaton.x * Time.deltaTime * Rotspeed;
            float yRotateMove = DeltaRaton.y * Time.deltaTime * Rotspeed;

            Vector3 stagePosition = ShowPos.transform.position;

            _Cam.transform.RotateAround(stagePosition, Vector3.right, yRotateMove);
            _Cam.transform.RotateAround(stagePosition, Vector3.up, xRotateMove);

            _Cam.transform.LookAt(stagePosition);
        }
        

    }

    public void Next()
    {
        isPaused = false;
        if (showNum != Particles.Length - 1)
        {
            Particles[showNum].gameObject.SetActive(false);
            showNum += 1;
            Particles[showNum].gameObject.transform.position = ShowPos.transform.position;
            Particles[showNum].gameObject.SetActive(true);
        }
        else
        {
            Particles[showNum].gameObject.SetActive(false);
            showNum = 0;
            Particles[showNum].gameObject.transform.position = ShowPos.transform.position;
            Particles[showNum].gameObject.SetActive(true);

        }

    }

    public void Previous()
    {
        isPaused = false;
        if (showNum != 0)
        {
            Particles[showNum].gameObject.SetActive(false);
            showNum -= 1;
            Particles[showNum].gameObject.transform.position = ShowPos.transform.position;
            Particles[showNum].gameObject.SetActive(true);
        }
        else
        {
            Particles[showNum].gameObject.SetActive(false);
            showNum = Particles.Length -1;
            Particles[showNum].gameObject.transform.position = ShowPos.transform.position;
            Particles[showNum].gameObject.SetActive(true);
        }
        
    }

    public void PlayFX()
    {
        if (!Particles[showNum].IsAlive())
        {
            Particles[showNum].gameObject.transform.position = ShowPos.transform.position;
            Particles[showNum].gameObject.SetActive(true);
            Particles[showNum].Play();
        }
        if(isPaused)
        {
            Particles[showNum].Play();
            isPaused = false;
        }
    }

    public void PauseFX()
    {
        if (!isPaused)
        {
            isPaused = true;
            Particles[showNum].Pause();
        }
        else if (isPaused)
        {
            isPaused = false;
            Particles[showNum].Play();
        }
    }


}
