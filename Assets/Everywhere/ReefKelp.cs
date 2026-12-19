using System.Collections.Generic;
using UnityEngine;

// A ribbon per frond. Only the free end drifts in the current.
public sealed class ReefKelp : MonoBehaviour
{
    const int Rows=10;
    Mesh mesh;
    Material green;
    Vector3[] rest, vertices;

    public void Plant(Vector3[] channel)
    {
        var roots=new List<Vector3>();
        var triangles=new List<int>();
        var rng=new System.Random(481);
        float RandomBetween(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        Vector3 previous=new Vector3(0,66,-9);
        foreach(var next in channel)
        {
            for(int site=0;site<16;site++)
            {
                var origin=Vector3.Lerp(previous,next,site/16f)+Vector3.right*((site%2==0?1:-1)*RandomBetween(12,37));
                for(int n=0;n<9;n++)
                {
                    Vector3 sample=origin+new Vector3(RandomBetween(-3,3),12,RandomBetween(-3,3));
                    if(!Physics.Raycast(sample,Vector3.down,out var rock,110,~0,QueryTriggerInteraction.Ignore) ||
                       rock.normal.y<.46f || rock.rigidbody || rock.transform.IsChildOf(transform))continue;
                    float length=RandomBetween(2,7);
                    Vector3 span=Quaternion.Euler(0,RandomBetween(0,180),0)*Vector3.right*RandomBetween(.12f,.29f);
                    for(int i=0;i<Rows;i++)
                    {
                        float f=i/(Rows-1f);
                        int k=roots.Count;
                        var center=rock.point+Vector3.up*(f*length-.08f)+Vector3.right*(.6f*f*f);
                        var width=span*(.16f+.84f*Mathf.Sin(f*Mathf.PI));
                        roots.Add(center-width);roots.Add(center+width);
                        if(i!=0)triangles.AddRange(new[]{k-2,k,k-1,k-1,k,k+1});
                    }
                }
            }
            previous=next;
        }
        if(roots.Count==0){enabled=false;return;}
        green=new Material(Resources.Load<CampaignArt>("CampaignArt").bulkheadSteel.shader);
        green.SetColor("_BaseColor",new Color(.12f,.32f,.18f));
        green.SetFloat("_Cull",0);
        green.SetFloat("_Smoothness",.22f);
        mesh=new Mesh{name="Channel kelp"};
        mesh.MarkDynamic();
        rest=roots.ToArray();vertices=new Vector3[rest.Length];
        mesh.vertices=rest;mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial=green;
    }

    void Update()
    {
        if(!mesh)return;
        for(int i=0;i<rest.Length;i+=2)
        {
            float t=(i/2%Rows)/(Rows-1f);
            float phase=Time.time*1.14f+rest[i].z*.27f+rest[i].x*.08f-t*1.8f;
            var flow=new Vector3(Mathf.Sin(phase),-.17f,Mathf.Cos(phase*.74f)*.41f)*(t*t);
            vertices[i]=rest[i]+flow;
            vertices[i+1]=rest[i+1]+flow;
        }
        mesh.vertices=vertices;
    }
    void OnDestroy(){if(mesh)Destroy(mesh);if(green)Destroy(green);}
}