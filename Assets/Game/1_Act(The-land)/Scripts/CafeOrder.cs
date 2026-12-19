using UnityEngine;
using UnityEngine.InputSystem;

public sealed class CafeOrder : MonoBehaviour
{
    Movement customer;
    FieldStation props;
    PropHandling hands;
    HandlingProp cup;
    string drink, hint;
    float prepared;
    bool served;

    void Start()
    {
        customer=FindFirstObjectByType<Movement>();
        props=FindFirstObjectByType<FieldStation>();
        if(customer) hands=customer.View.GetComponent<PropHandling>();
    }

    void Update()
    {
        hint=null;
        if(!customer || !customer.OnFoot || !hands || !props || Time.timeScale<=0)return;
        Vector3 p=transform.InverseTransformPoint(customer.transform.position);
        if(served)
        {
            if(cup && hands.Held==cup && p.z< -3.55f)
            {
                hands.Drink();
                cup=null;
            }
            return;
        }
        if(Mathf.Abs(p.x)>1.65f || p.z< -1.5f || p.z>.27f || hands.Held)return;
        if(drink==null)
        {
            hint="Harbour Coffee     /     [1] Coffee     [2] Tea";
            var keyboard=Keyboard.current;
            if(keyboard==null)return;
            if(keyboard.digit1Key.wasPressedThisFrame)drink="Coffee";
            else if(keyboard.digit2Key.wasPressedThisFrame)drink="Tea";
            else return;
            GetComponentInParent<StreetLife>()?.Say(drink.ToLowerInvariant(),transform.position+Vector3.forward*1.8f);
            prepared=Time.time+2.15f;
        }
        hint="Barista    /    One "+drink.ToLowerInvariant()+", coming up.";
        if(Time.time<prepared)return;
        var point=transform.TransformPoint(new Vector3(Mathf.Clamp(p.x,-.82f,.82f),1.05f,.37f));
        if(Vector3.Distance(point,customer.View.transform.position)>2.35f)return;
        cup=props.Serve(point);
        if(!cup)return;
        var liquid=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        liquid.GetComponent<Collider>().enabled=false;
        liquid.transform.SetParent(cup.transform,false);
        liquid.transform.localScale=new Vector3(cup.Size.z*.81f,.001f,cup.Size.z*.81f);
        liquid.transform.localPosition=cup.AxisOffset+Vector3.up*cup.Size.y*.32f;
        var tint=new MaterialPropertyBlock();
        tint.SetColor("_BaseColor",drink=="Tea"?new Color(.57f,.24f,.06f):new Color(.17f,.065f,.025f));
        liquid.GetComponent<Renderer>().SetPropertyBlock(tint);
        hands.Accept(cup);
        served=true;
    }

    void OnGUI()
    {
        if(CampaignPause.Open)return;
        if(hint!=null)CampaignText.Box(new Rect(Screen.width*.5f-183,Screen.height*.65f,366,32),hint);
    }
}