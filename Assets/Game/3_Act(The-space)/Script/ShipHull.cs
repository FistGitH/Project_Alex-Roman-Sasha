using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class ShipChapter
{
    [SerializeField] Material deckPlate,bulkheadSteel;
    [SerializeField] GameObject deckSections;
    void FinishHull(){
        Instantiate(deckSections,transform,false);
        var panes=new List<Bounds>();
        var renderers=GetComponentsInChildren<MeshRenderer>();
        var cool=new Material(bulkheadSteel.shader){name="White-blue service strip"};
        cool.EnableKeyword("_EMISSION");cool.SetColor("_EmissionColor",new Color(2.1f,3.8f,4.4f));assets.Add(cool);
        var red=new Material(cool);red.SetColor("_EmissionColor",new Color(4,.06f,.025f));assets.Add(red);
        foreach(var r in renderers){
            var mat=r.sharedMaterial;
            if(!mat)continue;
            if(mat==exteriorGlass){
                var bnd=r.bounds;bool alongX=bnd.size.x>bnd.size.z;var direction=alongX?Vector3.forward:Vector3.right;
                if(Mathf.Max(bnd.size.x,bnd.size.z)>1 && BeyondPane(bnd,direction) && BeyondPane(bnd,-direction)){
                    r.sharedMaterial=bulkheadSteel;r.shadowCastingMode=ShadowCastingMode.TwoSided;
                }else panes.Add(bnd);
                continue;
            }
            var shape=r.bounds;
            bool flatDeck=r.name.StartsWith("Plane.") && shape.size.y<.12f && Mathf.Abs(shape.center.y)<.2f &&
                Mathf.Min(shape.size.x,shape.size.z)>1.2f;
            if(flatDeck || r.name.EndsWith(" | deck") || r.name.EndsWith(" | floor")){
                r.sharedMaterial=bulkheadSteel;
                continue;
            }
            bool wall=r.name.EndsWith(" | bulkhead") || mat.name.Contains("WallsOfSpaceShipCorridor");
            if(!wall || r.bounds.size.y<2.1f)continue;
            var b=r.bounds;bool x=b.size.x>b.size.z;float length=x?b.size.x:b.size.z;
            if(length<2.2f || Mathf.Min(b.size.x,b.size.z)>1.3f)continue;
            var axis=x?Vector3.right:Vector3.forward;var normal=x?Vector3.forward:Vector3.right;
            var support=r.GetComponent<Collider>();
            if(!support || !support.enabled || support.isTrigger)continue;
            float depth=x?b.size.z:b.size.x;
            int modules=Mathf.Max(1,Mathf.RoundToInt(length/3.5f));
            for(int j=0;j<modules;j++){
                var center=b.center+axis*(length*((j+.5f)/modules-.5f));
                float width=Mathf.Min(1.25f,length/modules*.6f);
                for(int face=-1;face<=1;face+=2){
                    Vector3 outwards=normal*face;
                    var origin=center+Vector3.up*.39f+outwards*(depth*.5f+.25f);
                    if(!support.Raycast(new Ray(origin,-outwards),out var middle,depth+.3f) ||
                        Vector3.Dot(middle.normal,outwards)<.92f)continue;
                    bool seated=true;
                    for(int end=-1;end<=1;end+=2){
                        if(!support.Raycast(new Ray(origin+axis*(width*.5f*end),-outwards),out var edge,depth+.3f) ||
                           Mathf.Abs(edge.distance-middle.distance)>.035f){seated=false;break;}
                    }
                    if(!seated)continue;
                    var plate=middle.point+outwards*.009f;
                    var size=axis*width+Vector3.up*.21f+normal*.022f;
                    art.Box(transform,"Inset service cover",plate,size,bulkheadSteel);
                    var strip=plate+Vector3.up*.057f+outwards*.015f;
                    art.Box(poweredLights,"Recessed guide strip",poweredLights.InverseTransformPoint(strip),
                        axis*(width*.7f)+Vector3.up*.026f+normal*.008f,j%4==3?red:cool);
                }
            }
        }
        var lining=transform.Find("Pressure hull lining");
        if(!lining)foreach(var r in renderers)if(r.name=="Pressure hull lining"){lining=r.transform;break;}
        if(!lining)return;
        var filter=lining.GetComponent<MeshFilter>();var original=filter.sharedMesh;
        var src=original.vertices;var normals=original.normals;
        var vertices=new List<Vector3>();var indices=new List<int>();var uv=new List<Vector2>();
        for(int i=0;i+3<src.Length;i+=4){
            var n=normals[i];int depth=Mathf.Abs(n.y)>.9f?1:Mathf.Abs(n.x)>.9f?0:2;
            int u=(depth+1)%3,v=(depth+2)%3;var bounds=new Bounds(src[i],Vector3.zero);
            for(int j=1;j<4;j++)bounds.Encapsulate(src[i+j]);
            var patches=new List<Rect>{Rect.MinMaxRect(bounds.min[u],bounds.min[v],bounds.max[u],bounds.max[v])};
            if(depth!=1)foreach(var pane in panes){
                var center=lining.InverseTransformPoint(pane.center);
                if(pane.size[depth]>1 || Mathf.Abs(center[depth]-src[i][depth])>1.5f)continue;
                var cut=Rect.MinMaxRect(center[u]-pane.extents[u],center[v]-pane.extents[v],center[u]+pane.extents[u],center[v]+pane.extents[v]);
                for(int j=patches.Count-1;j>=0;j--){
                    var a=patches[j];if(!a.Overlaps(cut))continue;patches.RemoveAt(j);
                    float l=Mathf.Max(a.xMin,cut.xMin),r=Mathf.Min(a.xMax,cut.xMax),b=Mathf.Max(a.yMin,cut.yMin),t=Mathf.Min(a.yMax,cut.yMax);
                    AddRect(patches,a.xMin,a.yMin,l,a.yMax);AddRect(patches,r,a.yMin,a.xMax,a.yMax);
                    AddRect(patches,l,a.yMin,r,b);AddRect(patches,l,t,r,a.yMax);
                }
            }
            foreach(var a in patches){
                int first=vertices.Count;
                for(int j=0;j<4;j++){
                    int k=n[depth]<0?(4-j)%4:j;
                    var pt=src[i]-n*.018f;pt[u]=k==1||k==2?a.xMax:a.xMin;pt[v]=k>=2?a.yMax:a.yMin;
                    vertices.Add(pt);uv.Add(new Vector2(pt[u],pt[v])*.55f);
                }
                indices.AddRange(new[]{first,first+1,first+2,first,first+2,first+3});
            }
        }
        var mesh=new Mesh{name="Windowed pressure shell"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateTangents();assets.Add(mesh);
        filter.sharedMesh=mesh;var skin=lining.GetComponent<MeshRenderer>();skin.sharedMaterial=bulkheadSteel;skin.shadowCastingMode=ShadowCastingMode.TwoSided;
    }
    bool BeyondPane(Bounds pane,Vector3 direction){
        float offset=Vector3.Dot(pane.extents,new Vector3(Mathf.Abs(direction.x),0,Mathf.Abs(direction.z)))+.4f;
        foreach(var hit in Physics.RaycastAll(pane.center+direction*offset,direction,245,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
            if(hit.distance<1 || !hit.transform.IsChildOf(transform) || hit.transform.name=="Pressure hull lining")continue;
            var surface=hit.collider.bounds;
            if(surface.size.y>1.3f && Mathf.Max(surface.size.x,surface.size.z)>2.1f)return true;
        }
        return false;
    }
    static void AddRect(List<Rect> list,float x,float y,float right,float top){
        if(right-x>.001f && top-y>.001f)list.Add(Rect.MinMaxRect(x,y,right,top));
    }
}