using UnityEngine;
using System.Collections.Generic;

// Close-up geometry in the original prop's measured envelope. Keep the centre
// of the cylindrical grip separate from the centre of the box with the handle.
internal static class Stoneware
{
    public static Mesh Create(Vector3 size)
    {
        float r=size.z*.5f, h=size.y;
        var vertices=new List<Vector3>();
        var uvs=new List<Vector2>();
        var shell=new List<int>();
        var trim=new List<int>();
        var inside=new List<int>();
        var profile=new Vector2[]{
            new(0,.034f),new(.58f,.034f),new(.67f,.03f),new(.69f,.008f),new(.70f,0),
            new(.76f,0),new(.78f,.006f),new(.79f,.028f),new(.88f,.038f),
            new(.94f,.054f),new(.965f,.078f),new(.974f,.108f),new(.982f,.27f),
            new(.996f,.78f),new(.998f,.883f),new(.998f,.894f),new(.999f,.914f),
            new(.999f,.938f),new(1,.975f),new(.998f,.986f),new(.988f,.995f),
            new(.969f,1),new(.95f,.998f),new(.932f,.991f),new(.923f,.978f),
            new(.917f,.82f),new(.905f,.28f),new(.89f,.18f),new(.86f,.134f),
            new(.81f,.11f),new(.74f,.098f),new(.65f,.095f),new(0,.095f)
        };
        void Ring(int first,int count,List<int> indices)
        {
            for(int j=0;j<count;j++)
            {
                int a=first+j,b=first+(j+1)%count;
                indices.Add(a); indices.Add(a+count); indices.Add(b);
                indices.Add(b); indices.Add(a+count); indices.Add(b+count);
            }
        }
        const int slices=128;
        for(int i=0;i<profile.Length;i++)
        {
            var p=profile[i];
            for(int j=0;j<slices;j++)
            {
                float a=j*Mathf.PI*2/slices;
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                vertices.Add(dir*(p.x*r)+Vector3.up*((p.y-.5f)*h));
                uvs.Add(new Vector2(.5f+dir.x*.15f,.2f+.5f*p.y));
            }
            if(i>0) Ring((i-1)*slices,slices,i==15 || i==17 ? trim : i>=25 ? inside : shell);
        }
        // Sweep an oval section around the ear and flare both joins.
        const int links=64, steps=24;
        float depth=size.x-size.z;
        for(int i=0;i<=links;i++)
        {
            float angle=i*Mathf.PI/links;
            float sin=Mathf.Sin(angle),cos=Mathf.Cos(angle);
            float gauge=.0066f+.0035f*Mathf.Pow(cos,8);
            float span=depth+.004f-.0066f;
            Vector3 center=new Vector3(-r+.004f-span*sin,h*(.31f*cos-.018f),0);
            Vector3 normal=new Vector3(-h*.31f*sin,span*cos,0).normalized;
            int start=vertices.Count;
            for(int j=0;j<steps;j++)
            {
                float a=j*2*Mathf.PI/steps;
                vertices.Add(center+gauge*(normal*Mathf.Cos(a)+Vector3.forward*(1.22f*Mathf.Sin(a))));
                uvs.Add(new Vector2(.42f+.08f*Mathf.Cos(a),.2f+.5f*i/links));
            }
            if(i>0)Ring(start-steps,steps,shell);
        }
        var mesh=new Mesh{name="Stoneware / rolled lip and foot ring"};
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uvs);
        mesh.subMeshCount=3;
        mesh.SetTriangles(shell,0);
        mesh.SetTriangles(trim,1);
        mesh.SetTriangles(inside,2);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
