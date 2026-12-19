using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// Shared between the walking, driving, helm and orbital rigs. All generated GPU
// resources belong to this particular instance, not the imported mesh or materials.
public sealed class ArmSurfaces : MonoBehaviour
{
    readonly List<Object> owned = new List<Object>();
    Mesh band;
    Material[] finishes;

    public void Setup(Material sleeve,Material hand)
    {
        var art=Resources.Load<CampaignArt>("CampaignArt");
        var pack=Resources.Load<Shader>("PackSkin");
        if(pack && pack.isSupported)
        {
            var convert=new Material(pack);
            Skin(hand,art.handNormal,art.handRoughness,convert);
            Skin(sleeve,art.armNormal,art.armRoughness,convert);
            Destroy(convert);
        }

        Material Trim(string label,Color color,float smoothness,float metal)
        {
            var m=new Material(art.bulkheadSteel.shader){name=label};
            m.SetColor("_BaseColor",color);
            m.SetFloat("_Metallic",metal);
            m.SetFloat("_Smoothness",smoothness);
            owned.Add(m);
            return m;
        }
        finishes=new[]{
            Trim("Graphite weave",new Color(.14f,.17f,.18f),.19f,0),
            Trim("Folded binding",new Color(.062f,.076f,.085f),.34f,0),
            Trim("Worn thread",new Color(.54f,.44f,.30f),.17f,0),
            Trim("Brushed ferrule",new Color(.4f,.43f,.44f),.53f,.74f)
        };
        band=MakeBand();
        owned.Add(band);
    }

    void Skin(Material finish,Texture2D normal,Texture2D roughness,Material convert)
    {
        if(!normal || !roughness || !finish.HasProperty("_BumpMap"))return;
        finish.EnableKeyword("_NORMALMAP");
        finish.SetTexture("_BumpMap",normal);
        finish.SetFloat("_BumpScale",.85f);
        var map=new RenderTexture(roughness.width,roughness.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear)
        {
            name="Skin microfacets",useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear
        };
        var old=RenderTexture.active;
        Graphics.Blit(roughness,map,convert);
        RenderTexture.active=old;
        owned.Add(map);
        finish.SetFloat("_WorkflowMode",1);
        finish.DisableKeyword("_SPECULAR_SETUP");
        finish.SetFloat("_Metallic",0);
        finish.SetFloat("_Smoothness",.9f);
        finish.EnableKeyword("_METALLICSPECGLOSSMAP");
        finish.SetTexture("_MetallicGlossMap",map);
    }

    public Transform Strap(Transform eye)
    {
        var go=new GameObject("Stitched wrist support",typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(eye,false);
        go.transform.localScale=new Vector3(1,.95f,1);
        go.GetComponent<MeshFilter>().sharedMesh=band;
        var r=go.GetComponent<MeshRenderer>();
        r.sharedMaterials=finishes;
        r.shadowCastingMode=ShadowCastingMode.Off;
        return go.transform;
    }

    static Mesh MakeBand()
    {
        var points=new List<Vector3>();
        var uvs=new List<Vector2>();
        var parts=new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>()};
        void Strip(int part,float start,float end,float lower,float upper,float r1,float r2,int count)
        {
            for(int i=0;i<=count;i++)
            {
                float t=Mathf.Lerp(start,end,i/(float)count);
                float a=t*Mathf.PI*2;
                float cord=part==0?.00036f*Mathf.Cos(90*a):0;
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)*.94f);
                int n=points.Count;
                points.Add(dir*(r1+cord)+Vector3.up*lower);
                points.Add(dir*(r2+cord)+Vector3.up*upper);
                uvs.Add(new Vector2(t,0));uvs.Add(new Vector2(t,1));
                if(i==count)continue;
                parts[part].AddRange(new[]{n,n+1,n+2,n+2,n+1,n+3});
            }
        }
        Strip(0,0,1,-.018f,.018f,.044f,.042f,360);
        foreach(int sign in new[]{-1,1})
        {
            float y=sign*.018f,r=sign<0?.0445f:.0425f;
            Strip(1,0,1,y-.002f,y+.002f,r,r,96);
            if(sign>0)Strip(1,0,1,y+sign*.002f,y+sign*.0024f,r,.017f,96);
            if(sign<0)Strip(1,0,1,y-.0024f,y-.002f,.017f,r,96);
            for(int i=0;i<54;i++)
            {
                float seam=sign*.013f;
                Strip(2,i/54f,(i+.64f)/54f,seam-.00053f,seam+.00053f,r+.0006f,r+.0006f,3);
            }
        }
        Strip(1,.125f,.20f,-.018f,.018f,.045f,.043f,12);
        Strip(3,.145f,.18f,-.015f,.015f,.0458f,.0438f,10);
        Strip(1,.15f,.175f,-.011f,.011f,.0462f,.0442f,10);
        var mesh=new Mesh{name="Woven wristband"};
        mesh.SetVertices(points);mesh.SetUVs(0,uvs);mesh.subMeshCount=parts.Length;
        for(int i=0;i<parts.Length;i++)mesh.SetTriangles(parts[i],i);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    void OnDestroy()
    {
        foreach(var asset in owned)if(asset)Destroy(asset);
    }
}
