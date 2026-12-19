using UnityEngine;

// Coordinates are anatomical: Z points from wrist to middle knuckle, Y to index.
// The two imported skeletons have different bone axes. Pose each segment using
// its real child joint instead of assuming a fixed Euler axis or a finger length.
internal sealed class FingerPose
{
    readonly Transform[,] joints = new Transform[5,4];
    readonly Quaternion[,] bind = new Quaternion[5,4];
    readonly float[] close = new float[5];
    readonly float[] rest = {0,9,15,20,26};
    readonly float[] spread = {0,4,0,-3,-7};
    readonly float[] pad = {.012f,.010f,.012f,.011f,.0085f};
    float pinch;

    public FingerPose(Transform wrist)
    {
        foreach(var t in wrist.GetComponentsInChildren<Transform>())
        {
            if (!t.name.StartsWith("Finger_") || t.name.EndsWith("_end") || t.childCount==0)continue;
            int digit=t.name[7]-'1', link=t.name[9]-'1';
            if(digit<0 || digit>4 || link<0 || link>3)continue;
            joints[digit,link]=t;
            bind[digit,link]=t.localRotation;
        }
    }

    // Return a direction whose endpoint lies on the contact circle, using the
    // law of cosines. The extra radius reserves space for the pad of the finger.
    static Vector3 Wrap(Vector3 start, float length, Vector3 center, Vector3 axis,
        Vector3 tangent, float radius)
    {
        var radial=Vector3.ProjectOnPlane(start-center,axis);
        float distance=radial.magnitude;
        if(distance<.0001f || length<.0001f)return tangent;
        radial/=distance;
        var around=Vector3.Cross(axis,radial);
        if(Vector3.Dot(around,tangent)<0)around=-around;
        float inward=Mathf.Clamp((distance*distance+length*length-radius*radius)/(2*distance*length),-.6f,.87f);
        return around*Mathf.Sqrt(1-inward*inward)-radial*inward;
    }

    public void Apply(Transform wrist, Quaternion frame,float side,bool grip,bool braced,
        float amount,float reach,HandlingProp prop,float contact,float turning,float point,Transform rim,MorningArt.HandFrame gesture,float weight)
    {
        var forward=frame*Vector3.forward;
        var across=frame*Vector3.up;
        var inward=frame*Vector3.right*-side;
        float breathing=Mathf.Sin(Time.time*1.9f+side);
        pinch=Mathf.MoveTowards(pinch,contact,Time.deltaTime*6);
        for(int d=0;d<5;d++)
        {
            float pressure=(prop || rim) ? Mathf.SmoothStep(0,1,Mathf.Clamp01((pinch-.045f*d)*1.24f)) : 0;
            float target=braced ? 0 : grip ? .78f : amount;
            if(weight>0)
            {
                // A tool constrains the pads. Preserve the actor's independent
                // finger timing on approach, then yield to the physical grip.
                target=Mathf.Lerp(target,gesture.Curl(d),weight*(1-pressure)*.68f);
                target=Mathf.Clamp01(target+(d-2)*.018f*weight);
            }
            if(d==1)target*=1-point;
            else if(d>1)target=Mathf.Lerp(target,.54f,point);
            target+=Mathf.Abs(turning)*.045f*Mathf.Sin(Time.time*8+d);
            close[d]=Mathf.MoveTowards(close[d],target,Time.deltaTime*(4.6f-d*.29f));
            float curl=close[d];
            var previous=forward;
            for(int j=0;j<4;j++)
            {
                var joint=joints[d,j];
                if(!joint)break;
                joint.localRotation=bind[d,j];
                var segment=joint.GetChild(0).position-joint.position;
                if(segment.sqrMagnitude<.0000001f)continue;
                Vector3 desired;
                if(d==0)
                {
                    desired=segment.normalized;
                    if(!braced)
                    {
                        var oppose=inward*(.42f+.18f*j)+across*(.8f-.42f*j)+forward*(.74f-.12f*j);
                        desired=Vector3.Slerp(desired,oppose.normalized,curl);
                    }
                }
                else
                {
                    float baseBend=braced ? 1 : (rest[d]+breathing*1.4f)*(1-reach);
                    float angle=baseBend*(1+j*.68f)*(1-curl) + curl*(j==0?44:j==1?112:158);
                    float radians=angle*Mathf.Deg2Rad;
                    desired=forward*Mathf.Cos(radians)+inward*Mathf.Sin(radians)
                        +across*(spread[d]*Mathf.Deg2Rad*(1-curl));
                }
                if((prop || rim) && pressure>0)
                {
                    Vector3 touch;
                    if(rim || prop.Round)
                    {
                        var axis=rim ? rim.up : prop.transform.up;
                        var center=rim ? rim.position : prop.GripCenter;
                        if(Vector3.Dot(axis,across)<0)axis=-axis;
                        float r=(rim ? rim.lossyScale.x : prop.Size.z)*.5f+pad[d];
                        if(d==0)
                        {
                            var aim=center-forward*(r*.92f)+across*(.035f-.004f*j)+inward*(.016f*(j-2));
                            touch=j<2 ? (aim-joint.position).normalized :
                                Wrap(joint.position,segment.magnitude,center,axis,inward,r);
                        }
                        else touch=Wrap(joint.position,segment.magnitude,center,axis,previous,r);
                    }
                    else
                    {
                        var edge=prop.GripCenter-forward*prop.EdgeDistance(forward);
                        float half=prop.Size.y*.5f;
                        if(d==0)
                        {
                            Vector3 thumb=edge+inward*(half+.01f)+across*.023f+forward*(.024f*j-.02f);
                            touch=(thumb-joint.position).normalized;
                        }
                        else
                        {
                            var touchPoint=edge+forward*(.054f+.026f*j)-inward*(half+.009f);
                            touch=Vector3.ProjectOnPlane(touchPoint-joint.position,across).normalized;
                        }
                    }
                    desired=Vector3.Slerp(desired.normalized,touch,pressure);
                }
                // Do not hyperextend the distal joints as the object is being turned.
                if(j>0)desired=Vector3.RotateTowards(previous,desired.normalized,1.31f,0);
                if(desired.sqrMagnitude>.0001f)
                    joint.rotation=Quaternion.FromToRotation(segment,desired)*joint.rotation;
                previous=desired.normalized;
            }
        }
    }
}
