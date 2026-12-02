using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class CloudTrail : MonoBehaviour
{
    enum State { Ready, Running, Won }
    State state;
    CloudPiece[] pieces;
    CloudPiece fox;
    SpriteRenderer foxArt;
    Camera view;
    AudioSource audioOut;
    AudioClip jump, coin, prism, flag, fall, win;
    Vector2 speed, spawn;
    float coyote, buffer, bannerUntil, deathLine, left, right;
    bool landed;
    int coins, prisms, coinTotal, prismTotal;
    string banner;
    GUIStyle style;

    // Long islands after checkpoints; leave the takeoff and landing edges free.
    [SerializeField] float[] thornPositions = { 71.6333f, 116.6833f, 161.2333f };
    const float ThornWidth = .875f;
    const float ThornHeight = .4375f;
    Rect[] thorns;
    Texture2D thornTexture;
    Sprite thornSprite;
    bool warnedAboutThorns;
    void Start()
    {
        pieces = FindObjectsByType<CloudPiece>();
        left=float.PositiveInfinity; right=float.NegativeInfinity; deathLine=float.PositiveInfinity;
        foreach (var p in pieces) {
            if(p.kind==CloudPiece.Kind.Fox) fox=p;
            if(p.kind==CloudPiece.Kind.Coin) coinTotal++;
            if(p.kind==CloudPiece.Kind.Prism) prismTotal++;
            if(p.kind==CloudPiece.Kind.Island) {
                var b=p.GetComponent<BoxCollider2D>().bounds;
                left=Mathf.Min(left,b.min.x); right=Mathf.Max(right,b.max.x);
                deathLine=Mathf.Min(deathLine,b.min.y-3);
            }
        }
        foxArt=fox.GetComponent<SpriteRenderer>(); spawn=fox.transform.position;
        view=Camera.main; audioOut=gameObject.AddComponent<AudioSource>();
        jump=Clip("Jump"); coin=Clip("Coin"); prism=Clip("Prism");
        flag=Clip("Flag"); fall=Clip("Fall"); win=Clip("Beacon");
        BuildThorns();
        Follow(true);
    }
    void BuildThorns()
    {
        var hazards = new System.Collections.Generic.List<Rect>();
        foreach(float x in thornPositions)
        {
            foreach(var island in pieces)
            {
                if(island.kind!=CloudPiece.Kind.Island || !island.TryGetComponent(out BoxCollider2D floor)) continue;
                var bounds=floor.bounds;
                if(x<bounds.min.x+1.5f || x>bounds.max.x-1.5f) continue;
                if(!thornSprite) MakeThornSprite();
                var hazard=new GameObject("Cum gai - "+(hazards.Count+1));
                hazard.transform.SetParent(transform,false);
                hazard.transform.position=new Vector3(x,bounds.max.y,0);
                var art=hazard.AddComponent<SpriteRenderer>();
                art.sprite=thornSprite;
                art.sortingOrder=4;
                // Fit the hitbox to the colored spikes, not their transparent border.
                hazards.Add(new Rect(x-ThornWidth*.40f,bounds.max.y,ThornWidth*.80f,ThornHeight*.84f));
                break;
            }
        }
        thorns=hazards.ToArray();
    }

    void MakeThornSprite()
    {
        string[] pixels={
            ".......d......",
            "...d...dh..d..",
            "...dh.ddh..dh.",
            "..ddh.dhh.ddh.",
            ".ddchddchddch.",
            "ddcccddcccddcd",
            "dddddddddddddd"
        };
        thornTexture=new Texture2D(14,7,TextureFormat.RGBA32,false)
            {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        var outline=new Color32(59,29,59,255);
        var fill=new Color32(223,71,116,255);
        var highlight=new Color32(255,194,142,255);
        var transparent=new Color32(0,0,0,0);
        for(int y=0;y<pixels.Length;y++)
            for(int x=0;x<pixels[y].Length;x++)
                thornTexture.SetPixel(x,pixels.Length-1-y,pixels[y][x] switch
                    { 'd'=>outline, 'c'=>fill, 'h'=>highlight, _=>transparent });
        thornTexture.Apply();
        thornSprite=Sprite.Create(thornTexture,new Rect(0,0,14,7),new Vector2(.5f,0),14f/ThornWidth);
    }

    void OnDestroy()
    {
        if(thornSprite) Destroy(thornSprite);
        if(thornTexture) Destroy(thornTexture);
    }

    bool HitsThorn(Vector2 from,Vector2 to)
    {
        foreach(var thorn in thorns)
        {
            if(Mathf.Max(from.x,to.x)+.18f<=thorn.xMin ||
               Mathf.Min(from.x,to.x)-.18f>=thorn.xMax) continue;
            if(Mathf.Min(from.y,to.y)<thorn.yMax && Mathf.Max(from.y,to.y)+.65f>thorn.yMin) return true;
        }
        return false;
    }

    void Respawn(string reason)
    {
        fox.transform.position=spawn;
        speed=Vector2.zero;
        landed=false;
        coyote=buffer=0;
        fox.Frame(0);
        Sound(fall);
        Message(reason);
        Follow(true);
    }

    static AudioClip Clip(string name) => Resources.Load<AudioClip>("CloudAudio/"+name);
    void Sound(AudioClip clip) { if(clip) audioOut.PlayOneShot(clip,.42f); }
    void Message(string words) { banner=words; bannerUntil=Time.time+2; }
    void Update()
    {
        var k=Keyboard.current; if(k==null) return;
        bool press=k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame;
        if(state!=State.Running) {
            if(press || k.enterKey.wasPressedThisFrame) {
                if(state==State.Won) SceneManager.LoadScene(gameObject.scene.name);
                else state=State.Running;
            }
            return;
        }
        float dt=Mathf.Min(.035f,Time.deltaTime);
        float x=(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);
        buffer=press ? .13f : buffer-dt;
        coyote=landed ? .10f : coyote-dt;
        if(buffer>0 && coyote>0) { speed.y=9.5f; buffer=coyote=0; Sound(jump); }
        bool hold=k.spaceKey.isPressed || k.wKey.isPressed || k.upArrowKey.isPressed;
        if(!hold) speed.y=Mathf.Min(speed.y,5.3f);
        Vector2 prev=fox.transform.position;
        speed.x=Mathf.MoveTowards(speed.x,6.5f*x,48*dt); speed.y-=25*dt;
        Vector2 pos=prev+speed*dt; pos.x=Mathf.Clamp(pos.x,left+.25f,right-.25f);
        landed=false;
        foreach(var p in pieces) {
            if(p.kind!=CloudPiece.Kind.Island) continue;
            var bounds=p.GetComponent<BoxCollider2D>().bounds;
            if(speed.y<=0 && prev.y>=bounds.max.y-.015f && pos.y<=bounds.max.y &&
               pos.x+.22f>bounds.min.x && pos.x-.22f<bounds.max.x) {
                landed=true; speed.y=0; pos.y=bounds.max.y;
            }
        }
        if(pos.y<deathLine)
        {
            Respawn("Thử lại từ cờ gần nhất");
            return;
        }
        if(HitsThorn(prev,pos))
        {
            Respawn("Chạm gai! Thử nhảy qua.");
            return;
        }
        if(!warnedAboutThorns && thorns.Length>0 && pos.x>thorns[0].center.x-4.5f &&
           pos.x<thorns[0].xMin)
        {
            warnedAboutThorns=true;
            Message("Có gai phía trước. Nhấn giữ Space để nhảy!");
        }
        fox.transform.position=pos;
        if(x!=0) foxArt.flipX=x<0;
        fox.Frame(!landed?3:Mathf.Abs(speed.x)>.1f?1+(int)(Time.time*9)%2:0);
        foreach(var p in pieces) {
            if(p.activated || Vector2.Distance(pos+Vector2.up*.5f,p.transform.position)>.98f) continue;
            switch(p.kind) {
                case CloudPiece.Kind.Coin: coins++; Sound(coin); p.activated=true; p.gameObject.SetActive(false); break;
                case CloudPiece.Kind.Prism:
                    prisms++; Sound(prism); p.activated=true; p.gameObject.SetActive(false);
                    Message(prisms==prismTotal?"Đã đủ tinh thể · Đến hải đăng!":"Đã nhặt tinh thể"); break;
                case CloudPiece.Kind.Flag:
                    p.activated=true; p.Frame(1); spawn=p.origin; Sound(flag); Message("Đã lưu điểm hồi sinh"); break;
                case CloudPiece.Kind.Beacon:
                    if(prisms==prismTotal) { p.Frame(1); state=State.Won; Sound(win); break; }
                    else Message("Hải đăng cần đủ "+prismTotal+" tinh thể");
                    break;
            }
            if(state==State.Won) break;
        }
        Follow(false);
    }
    void Follow(bool snap)
    {
        float half=view.orthographicSize*view.aspect;
        float min=left+half-1, max=Mathf.Max(min,right-half+1);
        var target=new Vector3(Mathf.Clamp(fox.transform.position.x+2,min,max),2,-10);
        view.transform.position=snap?target:Vector3.Lerp(view.transform.position,target,1-Mathf.Exp(-7*Time.deltaTime));
    }
    void Panel(Rect rect) { GUI.color=new Color(.09f,.17f,.22f,.94f); GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color=Color.white; }
    void Line(float x,float y,float w,string s,int size,Color color)
    {
        style.fontSize=size; style.normal.textColor=color; GUI.Label(new Rect(x,y,w,size*2),s,style);
    }
    void OnGUI()
    {
        if(!view || Event.current.type!=EventType.Repaint) return;
        if(style==null) style=new GUIStyle(GUI.skin.label) {fontStyle=FontStyle.Bold};
        var matrix=GUI.matrix; var tint=GUI.color;
        float scale=Mathf.Min(Screen.width/760f,Screen.height/430f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale,h=Screen.height/scale;
        var honey=new Color(1,.80f,.45f);
        if(state==State.Running) {
            Panel(new Rect(16,14,208,36));
            Line(26,18,194,"Xu  "+coins+"/"+coinTotal+"     Tinh thể  "+prisms+"/"+prismTotal,16,Color.white);
            if(Time.time<bannerUntil) { Panel(new Rect(16,54,Mathf.Min(w-32,370),29)); Line(24,56,Mathf.Min(w-42,358),banner,14,honey); }
        } else {
            float y=h-148; Panel(new Rect(18,y,436,132));
            Line(34,y+8,407,state==State.Ready?"Trạm Đèn Mây":"Hải đăng đã sáng!",29,honey);
            Line(35,y+52,405,state==State.Ready?"Tìm ba tinh thể trên những đảo nổi.":"Đã thu thập "+coins+"/"+coinTotal+" xu và "+prisms+" tinh thể.",16,Color.white);
            Line(35,y+80,409,"A/D hoặc ← → di chuyển    ·    Space nhảy",14,Color.white);
            Line(35,y+103,405,state==State.Ready?"Enter để bắt đầu":"Enter để chơi lại",14,honey);
        }
        GUI.matrix=matrix; GUI.color=tint;
    }
}
