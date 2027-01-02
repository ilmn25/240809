using System;
using System.Collections;
using System.Runtime.Serialization;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public enum SceneMode {Menu, Game, GameOver}
public class Main : MonoBehaviour
{
    public const float MaxDeltaTime = 0.03f; 
    private const float FixedUpdateMS = 0.30f; 
            
    public static bool CreativeMode = false;
    public static bool Fly = false;
    public static SceneMode SceneMode = SceneMode.Menu;
    public static bool InGameplay => SceneMode == SceneMode.Game && !Intermission.Blocking;

    public static void GameOver()
    {
        SceneMode = SceneMode.GameOver;
        Environment.Stop();
    }

    public static void LeaveGame()
    {
        SceneMode = SceneMode.Menu;
        Environment.Stop();
    }
    
    public static LayerMask MaskMap;  
    public static LayerMask MaskStatic;
    public static LayerMask MaskEntity;
    public static int IndexMap;
    public static int IndexCollide;
    public static int IndexNoCollide;
    public static int IndexSemiCollide; 
    
    public static GameObject Player => PlayerInfo?.Machine?.gameObject;
    public static PlayerInfo PlayerInfo;
    public static GameObject ViewPortObject;
    public static GameObject CameraObject;
    public static GameObject LightIndoor;
    public static Light DirectionalLight;
    public static Light SpotLight;
    public static GameObject LightSelf;
    public static Volume Volume;
    public static Camera Camera;
    public static Camera GUICamera;
    public static GameObject GUIObject;
    public static TextMeshProUGUI GUIHudText;
    public static GameObject GUIDialogue;
    public static GameObject GUIImage;
    public static Image GUIImageRenderer;
    public static TextMeshProUGUI GUIDialogueText;
    public static GameObject GUIInv;
    public static GameObject GUICursor;
    public static GameObject GUICursorSlot;
 
    public static TextMeshProUGUI GUIMenu;
    public static TextMeshProUGUI GUIRecipe;
    public static TextMeshProUGUI GUISiege;
    public static TextMeshProUGUI GUIBell;
    public static TextMeshProUGUI GUIConsole;
    public void Awake()
    { 
        Time.fixedDeltaTime = FixedUpdateMS;
        Application.targetFrameRate = 100;
        Application.runInBackground = true;
        SetConstants(); 
        
        SurrogateSelector surrogateSelector = new SurrogateSelector();
        surrogateSelector.AddSurrogate(typeof(Vector3), new StreamingContext(StreamingContextStates.All), new Vector3SerializationSurrogate());
        surrogateSelector.AddSurrogate(typeof(Vector3Int), new StreamingContext(StreamingContextStates.All), new Vector3IntSerializationSurrogate());
        Helper.BinaryFormatter.SurrogateSelector = surrogateSelector; 
    }

    public void Start()
    {
        Cursor.visible = false;
        ScreenFade.FadeInFromBlack(1f, 1f);
        Environment.Snap(EnvironmentType.DayOvercast);
        
        Settings.Initialize();
        ViewPort.Initialize(); 
        Audio.Initialize();
        Control.Initialize();  
        ScreenDamageFlash.Initialize();
         
        Item.Initialize();
        Entity.Initialize(); 
        Block.Initialize();   
        HarvestableRegistry.Initialize();
        CombustionRegistry.Initialize();
        Item.InitializeStructureStats();
        
        Saves.Initialize();    
        GUIMain.Initialize();    
        EnvParticle.Initialize();    
        Event.Initialize();
        Terraform.Initialize();
        MapCull.Initialize();
    } 
    private void Update()
    {   
        HitStop.Update();
        GUIMain.UpdateMenu();
        ScreenFade.Update();
        ScreenDamageFlash.Update();
        FloatingText.Update();
        SpriteDebris.Update();
        PlacementEffect.Update();
        Environment.Update();
        if (Intermission.Active) Dialogue.Update();
        if (SceneMode != SceneMode.Game) return;
        MapLoad.Update();
        // A landing/extraction sequence only blacks the screen out: the player keeps control
        // the whole way through, so the camera has to keep following them — even once the
        // extraction unloads the party's machines.
        if (Intermission.Blocking || !Player)
        {
            if (Main.PlayerInfo != null) ViewPort.Update();
            return;
        }
        Environment.UpdateAmbient();
        Audio.Update();
        Terraform.Update();
        GUIMain.Update();
        Inventory.Update();
        Control.Update();
        MapCull.Update();
        PlayerLight.Update();
        ViewPort.Update();  
        Wildlife.Update();
        Siege.Update();
        Lightning.Update();
        Wind.Update();
    } 
    
    private void FixedUpdate()
    { 
        Scene.Update(); 
    }

    private void OnGUI()
    {
        ScreenFade.OnGUI();
        ScreenDamageFlash.OnGUI();
        FloatingText.OnGUI();
    }

    private void OnApplicationQuit()
    {
        Block.Dispose();
        Control.Save();
        if (SceneMode == SceneMode.Game) Saves.SaveGameNow();
        MapLoad.CancellationTokenSourceKillGame.Cancel();
    }

    public static void SetConstants()
    {  
        MaskMap  = LayerMask.GetMask("Map"); 
        MaskStatic  = LayerMask.GetMask("Collide", "Map"); 
        MaskEntity = LayerMask.GetMask("Collide", "NoCollide", "SemiCollide");
        IndexMap = LayerMask.NameToLayer("Map");
        IndexCollide = LayerMask.NameToLayer("Collide");
        IndexNoCollide = LayerMask.NameToLayer("NoCollide");
        IndexSemiCollide = LayerMask.NameToLayer("SemiCollide");
 
        ViewPortObject = GameObject.Find("Viewport");
        CameraObject = GameObject.Find("MainCamera");
        Camera = CameraObject.GetComponent<Camera>();
        LightIndoor = ViewPortObject.transform.Find("LightIndoor").gameObject;
        LightSelf = ViewPortObject.transform.Find("LightSelf").gameObject;   
        DirectionalLight = ViewPortObject.transform.Find("LightDir").gameObject.GetComponent<Light>();  
        SpotLight = ViewPortObject.transform.Find("LightSpot").gameObject.GetComponent<Light>();   
        Volume = CameraObject.gameObject.GetComponent<Volume>();
        GUICamera = GameObject.Find("HudCamera").GetComponent<Camera>();
        
        GUIObject = GameObject.Find("GUI");
        GUIMenu = GUIObject.transform.Find("Menu").GetComponent<TextMeshProUGUI>();
        GUIRecipe = GUIObject.transform.Find("Recipe").GetComponent<TextMeshProUGUI>();
        // Only shown while hovering a slot, so never let the authored scene text show.
        GUIRecipe.gameObject.SetActive(false);
        GUISiege = GUIObject.transform.Find("Siege").GetComponent<TextMeshProUGUI>();
        GUISiege.gameObject.SetActive(false);
        GUISiege.enableWordWrapping = false;
        GUISiege.overflowMode = TextOverflowModes.Overflow;
        GUIBell = GUIObject.transform.Find("Bell").GetComponent<TextMeshProUGUI>();
        GUIBell.gameObject.SetActive(false);
        GUIBell.enableWordWrapping = false;
        GUIBell.overflowMode = TextOverflowModes.Overflow;
        GUIConsole = GUIObject.transform.Find("Console").GetComponent<TextMeshProUGUI>();
        GUIInv = GUIObject.transform.Find("Inventory").gameObject;
        GUIHudText = GUIInv.transform.Find("HUD").GetComponent<TextMeshProUGUI>();
        GUIHudText.enableWordWrapping = false;
        GUIHudText.overflowMode = TextOverflowModes.Overflow;
        GUIDialogue = GUIObject.transform.Find("Dialogue").gameObject;
        GUIDialogueText = GUIDialogue.transform.Find("Text").GetComponent<TextMeshProUGUI>();
        GUIImage = GUIObject.transform.Find("Image").gameObject;
        GUIImageRenderer = GUIImage.GetComponent<Image>(); 

        GUICursor = GUIObject.transform.Find("Cursor").Find("Cursor").gameObject;
        GUICursorSlot = GUICursor.transform.Find("Slot").gameObject;
    }
    
 
}
