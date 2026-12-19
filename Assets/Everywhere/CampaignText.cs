using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;

// Keep the English source on each TMP object. Gameplay can compare and refresh
// its strings without accidentally translating an already translated value.
[DefaultExecutionOrder(950)]
public sealed class CampaignText : MonoBehaviour, ITextPreprocessor
{
    static readonly string[] codes={"en","ru","de"};
    public static readonly string[] Names={"English","Русский","Deutsch"};
    public static int Language {get;private set;}
    static readonly Dictionary<char,List<string[]>> terms=new();
    static readonly Dictionary<string,string> cache=new();
    static CampaignText current;
    TMP_FontAsset fallback;
    readonly Dictionary<TextMesh,string> signs=new();
    readonly HashSet<TMP_Text> pending=new();

    void Awake()
    {
        current=this;
        Language=Math.Max(0,Array.IndexOf(codes,PlayerPrefs.GetString("Language","en")));
        cache.Clear();
        if(terms.Count==0){
            foreach(var row in Resources.Load<TextAsset>("CampaignLexicon").text.Split('\n')){
                var cells=row.Trim().Split('|');
                if(cells.Length!=3 || cells[0].Length==0)continue;
                if(!terms.TryGetValue(cells[0][0],out var list))terms[cells[0][0]]=list=new();
                list.Add(cells);
            }
            foreach(var list in terms.Values)list.Sort((a,b)=>b[0].Length.CompareTo(a[0].Length));
        }
        fallback=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF - Fallback");
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(Changed);
    }
    void Start()=>Refresh();
    void OnDestroy(){
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(Changed);
        if(current==this)current=null;
    }
    static bool Letter(char ch)=>ch>='a'&&ch<='z'||ch>='A'&&ch<='Z';
    public static string T(string source){
        if(Language==0||string.IsNullOrEmpty(source))return source;
        if(cache.TryGetValue(source,out string result))return result;
        StringBuilder text=null;
        int last=0;
        for(int i=0;i<source.Length;i++){
            if(source[i]=='<'){
                int end=source.IndexOf('>',i);
                if(end>=0){i=end;continue;}
            }
            if(i>0 && Letter(source[i-1]) || !terms.TryGetValue(source[i],out var list))continue;
            foreach(var word in list){
                var key=word[0];int stop=i+key.Length;
                if(stop>source.Length || stop<source.Length && Letter(source[stop]) ||
                    string.CompareOrdinal(source,i,key,0,key.Length)!=0)continue;
                text??=new StringBuilder(source.Length+24);
                text.Append(source,last,i-last).Append(word[Language]);
                last=stop;i=stop-1;break;
            }
        }
        result=text==null?source:text.Append(source,last,source.Length-last).ToString();
        if(cache.Count>=1024)cache.Clear();
        return cache[source]=result;
    }
    public string PreprocessText(string text)=>T(text);
    void Changed(UnityEngine.Object target){
        if(target is TMP_Text label && label && label.textPreprocessor==null)pending.Add(label);
    }
    void LateUpdate(){
        if(pending.Count==0)return;
        foreach(var label in pending)if(label)Bind(label);
        pending.Clear();
    }
    public static void Register(TMP_Text label){if(current)current.Bind(label);}
    void Bind(TMP_Text t){
        if(t.textPreprocessor!=null && t.textPreprocessor is not CampaignText)return;
        if(t.font && fallback && t.font!=fallback){
            t.font.fallbackFontAssetTable??=new List<TMP_FontAsset>();
            if(!t.font.fallbackFontAssetTable.Contains(fallback))t.font.fallbackFontAssetTable.Add(fallback);
        }
        t.textPreprocessor=this;
        t.havePropertiesChanged=true;
        t.SetVerticesDirty();
    }
    void Refresh(){
        foreach(var label in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include,FindObjectsSortMode.None))Bind(label);
        foreach(var sign in FindObjectsByType<TextMesh>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
            if(!signs.TryGetValue(sign,out var original))signs[sign]=original=sign.text;
            sign.text=T(original);
        }
    }
    public static void Choose(int index){
        Language=Math.Clamp(index,0,2);cache.Clear();
        PlayerPrefs.SetString("Language",codes[Language]);PlayerPrefs.Save();
        if(current)current.Refresh();
        foreach(var list in FindObjectsByType<TMP_Dropdown>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(list.name=="ChangeLanguage")list.SetValueWithoutNotify(Language);
        var op=LocalizationSettings.InitializationOperation;
        if(op.IsDone)LocalizationHelper.SetLanguage(codes[Language]);
        else op.Completed+=_=>LocalizationHelper.SetLanguage(codes[Language]);
    }
    public static void Label(Rect rect,string message,GUIStyle style=null){
        var value=T(message);style??=GUI.skin.label;
        if(value!=message && rect.width>0){
            var content=new GUIContent(value);
            if(!style.wordWrap && style.CalcSize(content).x>rect.width){
                style=new GUIStyle(style);
                style.fontSize=Math.Max(10,(int)((style.fontSize==0?13:style.fontSize)*rect.width/style.CalcSize(content).x));
            }
        }
        GUI.Label(rect,value,style);
    }
    public static void Box(Rect rect,string message)=>GUI.Box(rect,T(message));
}

