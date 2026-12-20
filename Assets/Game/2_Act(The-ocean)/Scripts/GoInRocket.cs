using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class GoInRocket : MonoBehaviour
{
    [SerializeField] private inventory inv;
    [SerializeField] private int tilesneaded = 4;
    [SerializeField] private itemdata generatortile;
    [SerializeField] private GameObject intpanel;
    [SerializeField] private TextMeshProUGUI text;
    public string message = "press E to fix generator";
    public string message2 = "you dont have any generator tiles";
    private int tilescollected = 0;
    private bool playernear;
    private item[] parts;
    private key[] cards;
    private button[] controls;
    private Movement player;
    private TMP_Text objective;
    private float nextReport;
    private bool ownsPrompt;

    readonly System.Collections.Generic.Dictionary<Component,string> ids=new();
    string Id(Component part){
        var t=part.transform;
        var path=t.name;
        while(t.parent){t=t.parent;path=t.name+"/"+path;}
        var p=part.transform.position;
        return path+"@"+Mathf.RoundToInt(p.x*100)+","+Mathf.RoundToInt(p.y*100)+","+Mathf.RoundToInt(p.z*100);
    }
    public void Snapshot(){
        var s=CampaignSave.Data;
        s.installed=tilescollected;
        s.carried=inv.inv.Where(x=>x && x.data==generatortile).Sum(x=>x.amount);
        s.tools=inv.inv.OfType<fixbutton>().Where(x=>x && ids.ContainsKey(x)).Select(x=>ids[x]).ToArray();
        s.switches=controls.Where(x=>x && !x.gameObject.activeSelf).Select(x=>ids[x]).ToArray();
        s.repairs=controls.Where(x=>x && x.openable).Select(x=>ids[x]).ToArray();
        s.keys=cards.Where(x=>!x || !x.gameObject.activeSelf).Select(x=>ids[x]).ToArray();
        CampaignSave.Write();
    }
    void Restore(){
        var s=CampaignSave.Data;
        tilescollected=Mathf.Clamp(s.installed,0,tilesneaded-1);
        int installed=tilescollected,carried=Mathf.Clamp(s.carried,0,tilesneaded-installed);
        foreach(var control in controls){
            if(s.repairs.Contains(ids[control]))control.openable=true;
            if(s.switches.Contains(ids[control])){
                control.playernear=true;control.Activate();
            }
        }
        foreach(var card in cards)if(s.keys.Contains(ids[card]))card.TakeCard();
        foreach(var part in parts.OrderBy(x=>ids[x],System.StringComparer.Ordinal)){
            if(part is fixbutton tool){
                if(tool.Target && s.repairs.Contains(ids[tool.Target]))part.gameObject.SetActive(false);
                else if(s.tools.Contains(ids[tool]))part.TryPickup();
            }else if(part.data==generatortile){
                if(installed>0){installed--;part.gameObject.SetActive(false);}
                else if(carried>0 && part.TryPickup())carried--;
            }
        }
    }

    private void Start()
    {
        player = FindFirstObjectByType<Movement>();
        cards = FindObjectsByType<key>(FindObjectsSortMode.None);
        parts = FindObjectsByType<item>(FindObjectsSortMode.None);
        controls = FindObjectsByType<button>(FindObjectsSortMode.None);
        foreach(var part in parts)ids[part]=Id(part);
        foreach(var card in cards)ids[card]=Id(card);
        foreach(var control in controls)ids[control]=Id(control);
        if(CampaignSave.Continuing)Restore();
        objective = HorrorUI.Objective(intpanel.GetComponentInParent<Canvas>(true), "Power station");
        HorrorUI.Prompt((RectTransform)intpanel.transform);
        intpanel.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) playernear = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) playernear = false;
    }

    private item NearbyPart(Vector3 eye)
    {
        item closest = null;
        float range = 2.45f;
        foreach (var part in parts)
        {
            if (!part || !part.interact || !part.isActiveAndEnabled) continue;
            Vector3 point = part.mr ? part.mr.bounds.center : part.transform.position;
            float distance = Vector3.Distance(eye, point);
            if (distance > range) continue;
            if (Physics.Linecast(eye, point, out var obstruction, ~0, QueryTriggerInteraction.Ignore) &&
                obstruction.collider.gameObject != part.gameObject) continue;
            closest = part;
            range = distance;
        }
        return closest;
    }

    private key ReleasedCard(Vector3 eye)
    {
        foreach (var card in cards)
        {
            if (!card || !card.Released || !card.isActiveAndEnabled) continue;
            var center = card.transform.position;
            if (Vector3.Distance(eye, center) > 2.45f) continue;
            if (!Physics.Linecast(eye, center, out var hit, ~0, QueryTriggerInteraction.Ignore) ||
                hit.collider.gameObject == card.gameObject || hit.transform.IsChildOf(card.transform.parent)) return card;
        }
        return null;
    }

    private button NearbyControl()
    {
        button closest = null;
        float range = float.MaxValue;
        foreach (var control in controls)
        {
            if (!control || !control.isActiveAndEnabled || !control.playernear) continue;
            float distance = Vector3.SqrMagnitude(player.transform.position - control.transform.position);
            if (distance >= range) continue;
            closest = control;
            range = distance;
        }
        return closest;
    }

    private void Update()
    {
        if (!player || ScenePassage.Busy || Time.timeScale <= 0) return;
        bool pressed = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        int slot = inv.ininv(generatortile);
        int ready = slot >= 0 ? inv.inv[slot].amount : 0;
        if (Time.time >= nextReport)
        {
            nextReport = Time.time + .2f;
            string Guide(string task,Vector3 target)
            {
                var delta=target-player.transform.position;
                float angle=Vector3.SignedAngle(player.transform.forward,Vector3.ProjectOnPlane(delta,Vector3.up),Vector3.up);
                string direction=Mathf.Abs(angle)<22?"ahead":Mathf.Abs(angle)>145?"behind":angle<0?"left":"right";
                return $"{task}   /   {direction}   {delta.magnitude:0} m";
            }
            string hint="Follow the service corridor. Look for an unlocked door.";
            if(ready+tilescollected>=tilesneaded)
                hint=Guide("Return to launch generator",transform.position);
            else if(inv.SelectedItem is fixbutton selected && selected.Target && selected.Target.isActiveAndEnabled)
                hint=Guide("Repair matching switch [E]",selected.Target.transform.position);
            else
            {
                float best=float.PositiveInfinity;
                void Offer(Vector3 point,string action)
                {
                    float d=(point-player.transform.position).sqrMagnitude;
                    if(d>=best)return;
                    best=d;hint=Guide(action,point);
                }
                foreach(var guidepart in parts)
                    if(guidepart && guidepart.interact && guidepart.isActiveAndEnabled)
                        Offer(guidepart.transform.position,guidepart is fixbutton?"Collect tools [E]":"Take power tile [E]");
                foreach(var c in controls)
                    if(c && c.isActiveAndEnabled && c.openable)Offer(c.transform.position,"Activate switch [E]");
                foreach(var guidecard in cards)
                    if(guidecard && guidecard.isActiveAndEnabled && guidecard.Released)Offer(guidecard.transform.position,"Retrieve access card [E]");
                for(int j=0;j<inv.inv.Length;j++)
                    if(inv.inv[j] is fixbutton toolInBag && toolInBag.Target && toolInBag.Target.isActiveAndEnabled)
                        Offer(toolInBag.Target.transform.position,$"Equip tool [{j+1}] to repair switch");
            }
            objective.text = $"Launch power    {tilescollected}/{tilesneaded} installed    {ready} carried\n<size=78%>{hint}</size>";
        }

        var part = NearbyPart(player.View.transform.position);
        var control = NearbyControl();
        var card = ReleasedCard(player.View.transform.position);
        if(!playernear)FocusLine.Offer(card?card.transform:part?part.transform:control?control.transform:null,3);
        bool focused = playernear || part || control || card;
        if (!focused && !ownsPrompt) return;
        ownsPrompt = focused;
        intpanel.SetActive(focused);
        if (playernear)
        {
            text.text = ready > 0 ? "[E]  Install generator tile" : "Find a generator tile in the base.";
            if (pressed && ready > 0)
            {
                FieldHands.Reach(transform.position);
                inv.it_remove(inv.inv[slot], 1);
                if (++tilescollected >= tilesneaded) LoadScene(); else Snapshot();
            }
        }
        else if (card)
        {
            text.text = "[E]  Take access card";
            if (pressed){card.TakeCard();Snapshot();}
        }
        else if (part)
        {
            bool full = inv.ininv(part) < 0 && !System.Array.Exists(inv.inv, current => !current);
            text.text = full ? "Inventory full" : part is fixbutton ? "[E]  Take repair tools" : "[E]  Take generator tile";
            if (pressed && !full && part.TryPickup()){if(part.invslot<inv.inv.Length)inv.cci=part.invslot;Snapshot();}
        }
        else if (control)
        {
            var tool = inv.SelectedItem as fixbutton;
            bool repair = tool && tool.Target == control;
            int match = System.Array.FindIndex(inv.inv, it => it is fixbutton f && f.Target == control);
            text.text = control.openable ? "[E]  Activate release" : repair ? "[E]  Repair switch" :
                match >= 0 ? $"[{match + 1}]  Select repair tools" : "Find repair tools for this switch.";
            if (!pressed || (!control.openable && !repair)) return;
            FieldHands.Reach(control.transform.position);
            if (!control.openable)
            {
                inv.it_remove(tool, 1);
                control.openable = true;
            }
            else control.Activate();
            Snapshot();
        }
    }

    public void LoadScene()
    {
        if (tilescollected >= tilesneaded) ScenePassage.Begin("RocketLaunching_Scene");
    }
}
