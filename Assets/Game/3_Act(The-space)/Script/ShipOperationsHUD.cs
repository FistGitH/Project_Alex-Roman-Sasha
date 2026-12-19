using UnityEngine;

public sealed partial class ShipChapter
{
    static readonly Color Instrument=new Color(.025f,.055f,.065f,.95f);
    static readonly Color Signal=HorrorUI.Signal;
    static GUIStyle instrumentType;
    static void Fill(Rect r,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
    static void InstrumentPanel(Rect r,string heading){
        HorrorUI.DrawFrame(r);
        instrumentType ??= new GUIStyle(GUI.skin.label) { wordWrap = true };
        instrumentType.normal.textColor = HorrorUI.Paper;
        instrumentType.fontSize = r.height <= 50 ? 15 : 18;
        instrumentType.alignment = r.height > 100 ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
        float height = r.height > 100 ? 34 : r.height - 8;
        CampaignText.Label(new Rect(r.x+16,r.y+4,r.width-32,height),heading,instrumentType);
    }
    void DrawOperations(float w,float h){
        float impact=Mathf.Clamp01(1-(Time.time-impactTime)/.72f);
        if(impact>0)Fill(new Rect(0,0,w,h),new Color(.83f,.77f,.60f,impact*.16f));
        var incident=IncidentText();
        if(incident!=null && console==ConsoleMode.Deck)InstrumentPanel(new Rect(20,100,650,56),incident+incidentBearing);
        if(alert!=null)InstrumentPanel(new Rect(w*.5f-210,h*.68f,420,42),alert);
        if(console==ConsoleMode.Deck)return;
        var panel=new Rect(w*.17f,h*.12f,w*.66f,h*.7f);
        if(console==ConsoleMode.EVA){
            Fill(new Rect(0,0,w,h*.045f),Instrument);Fill(new Rect(0,h*.95f,w,h*.05f),Instrument);
            CampaignText.Label(new Rect(w*.32f,h*.90f,w*.6f,30),"WASD   Thrusters      SPACE / CTRL   Ascend / descend");
            InstrumentPanel(new Rect(16,75,375,45),"EVA   /   "+Mathf.CeilToInt(suitAir)+" s     TETHER   "+Vector3.Distance(eyes.transform.position,tether).ToString("0.0")+" / 10 m");
            return;
        }
        if(console==ConsoleMode.Pulse){
            float left=Mathf.Clamp01((pulseTime-pulseWait)/pulseDuration),right=Mathf.Clamp01((pulseTime-rightDelay)/rightDuration);
            float mid=w*.5f,y=h*.48f;
            Fill(new Rect(mid-240,y-28,480,100),Instrument);
            var old=GUI.color;GUI.color=new Color(.35f,.48f,.49f,.65f);
            GUI.DrawTexture(new Rect(mid-18,y-18,36,36),heartGlyph);GUI.color=Signal;
            GUI.DrawTextureWithTexCoords(new Rect(mid-18-(caughtLeft?0:1-left)*190,y-18,18,36),heartGlyph,new Rect(0,0,.5f,1));
            GUI.DrawTextureWithTexCoords(new Rect(mid+(caughtRight?0:1-right)*190,y-18,18,36),heartGlyph,new Rect(.5f,0,.5f,1));
            GUI.color=old;CampaignText.Label(new Rect(mid-120,y+30,270,32),"LMB     /     MATCH THE PULSE     /     RMB     "+passes+" / 3");return;
        }
        InstrumentPanel(panel,console==ConsoleMode.Cameras?"SECURITY   /   "+videoViews[channel].name:
            console==ConsoleMode.Radar?"FLIGHT CONTROL   /   COLLISION RADAR":"COMMUNICATIONS   /   CARRIER LOCK");
        var inner=new Rect(panel.x+18,panel.y+44,panel.width-36,panel.height-98);
        if(console==ConsoleMode.Cameras){
            GUI.DrawTexture(inner,feed,ScaleMode.ScaleToFit);
            float sweep=Mathf.Repeat(Time.time*.28f,1);
            Fill(new Rect(inner.x,inner.y+sweep*inner.height,inner.width,2),new Color(.72f,.91f,.89f,.08f));
        }
        if(console==ConsoleMode.Radar){
            Fill(inner,new Color(.016f,.038f,.04f));
            for(int i=1;i<8;i++){Fill(new Rect(inner.x+i*inner.width/8,inner.y,1,inner.height),Instrument);
                Fill(new Rect(inner.x,inner.y+i*inner.height/8,inner.width,1),Instrument);}
            foreach(var rock in rocks)Fill(new Rect(inner.x+rock.x*inner.width-7,inner.y+rock.y*inner.height-7,14,14),new Color(.97f,.46f,.28f));
            Fill(new Rect(inner.x+craft.x*inner.width-9,inner.y+craft.y*inner.height-5,18,10),Signal);
        }
        if(console==ConsoleMode.Tune){
            float y=inner.center.y;Fill(new Rect(inner.x,y,inner.width,3),Color.gray);
            Fill(new Rect(inner.x+.685f*inner.width,y-10,.09f*inner.width,20),new Color(.1f,.42f,.38f));
            Fill(new Rect(inner.x+radioDial*inner.width,y-18,3,36),Color.white);
        }
        CampaignText.Label(new Rect(inner.x,inner.yMax+9,inner.width,35),console==ConsoleMode.Cameras?"A / D   Switch camera       Backspace   Disconnect":
            console==ConsoleMode.Radar?"A / D   Dodge       "+Mathf.CeilToInt(20-radarTime)+" s":"A / D   Tune       E   Confirm       Backspace   Disconnect");
    }
}
