using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ScallywagNights.World
{
    // Lightweight geographic plans stay on disk. Geometry exists only for active cells.
    // Plans are building envelopes, not a designation of furnished/operating businesses.
    internal static class RegionalBuildingGeometry
    {
        [Serializable] internal sealed class Ring { public float[] points; }
        [Serializable] internal sealed class Building
        {
            public string id;public float @base,height,foundationDepth;public int style,storeys;public bool cornices,surveyedEnvelope;
            public float[] footprint,roofTriangles;public Ring[] holes;
        }
        [Serializable] internal sealed class Land { public float y;public float[] points,triangles;public Ring[] holes; }
        [Serializable] internal sealed class Cell { public Building[] buildings;public Land[] land;public float[] roadTriangles; }
        sealed class Buffer
        {
            internal readonly byte kind,style;
            internal readonly List<Vector3> points=new();internal readonly List<Vector2> uv=new();internal readonly List<int> indices=new();
            internal Buffer(byte kind,byte style){this.kind=kind;this.style=style;}
            internal void Triangle(Vector3 a,Vector3 b,Vector3 c)
            {
                int at=points.Count;points.Add(a);points.Add(b);points.Add(c);
                uv.Add(new Vector2(a.x,a.z));uv.Add(new Vector2(b.x,b.z));uv.Add(new Vector2(c.x,c.z));indices.Add(at);indices.Add(at+1);indices.Add(at+2);
            }
            internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float u0,float u1,float v0,float v1,bool reverse=false)
            {
                int at=points.Count;points.Add(a);points.Add(b);points.Add(c);points.Add(d);
                uv.Add(new Vector2(u0,v0));uv.Add(new Vector2(u1,v0));uv.Add(new Vector2(u1,v1));uv.Add(new Vector2(u0,v1));
                if(reverse){indices.Add(at);indices.Add(at+1);indices.Add(at+2);indices.Add(at);indices.Add(at+2);indices.Add(at+3);}
                else{indices.Add(at);indices.Add(at+2);indices.Add(at+1);indices.Add(at);indices.Add(at+3);indices.Add(at+2);}
            }
            internal CityStreamer.Layer Layer()=>new(){kind=kind,sub=style,p=points.ToArray(),uv=uv.ToArray(),uv2=new Vector2[points.Count],i=indices.ToArray()};
        }
        sealed class Batches
        {
            const int VertexLimit=60000;
            readonly Dictionary<int,Buffer> active=new();readonly List<Buffer> all=new();
            internal Buffer Get(int kind,int style,int need=16)
            {
                int key=kind*256+style;
                if(!active.TryGetValue(key,out var buffer)||buffer.points.Count+need>VertexLimit)
                {buffer=new Buffer((byte)kind,(byte)style);active[key]=buffer;all.Add(buffer);}
                return buffer;
            }
            internal List<CityStreamer.Layer> Finish()
            {
                var result=new List<CityStreamer.Layer>();foreach(var buffer in all)if(buffer.indices.Count>0)result.Add(buffer.Layer());return result;
            }
        }

        internal static List<CityStreamer.Layer> Read(string path,bool detailed,Func<Vector2,bool> exclude=null)
        => Parse(File.ReadAllText(path),path,detailed,exclude);
        internal static List<CityStreamer.Layer> Parse(string text,string diagnosticFile,bool detailed,Func<Vector2,bool> exclude=null,SurveyedEnvelopes surveys=null)
        {
            var chart=JsonUtility.FromJson<Cell>(text);
            if(chart==null||(chart.buildings==null&&chart.land==null))throw new InvalidDataException("Regional cell has no geographic plans: "+diagnosticFile);
            if (surveys != null && chart.buildings != null)
                foreach (var building in chart.buildings) surveys.Apply(building);
            var result=Build(chart.buildings??Array.Empty<Building>(),detailed,exclude);
            var surfaces=new Batches();
            if(chart.land!=null)foreach(var land in chart.land)
            {
                if(land==null||!Finite(land.y))continue;
                var triangles=land.triangles;
                if((triangles==null||triangles.Length<6)&&land.holes?.Length>0)throw new InvalidDataException("Courtyard/water terrain needs source triangulation: "+diagnosticFile);
                triangles??=Triangulate(Normalize(land.points,false));
                AddSurface(surfaces,triangles,land.y,2,exclude);
            }
            if(chart.roadTriangles!=null)AddSurface(surfaces,chart.roadTriangles,.04f,3,exclude);
            result.AddRange(surfaces.Finish());return result;
        }
        internal static List<CityStreamer.Layer> Build(IEnumerable<Building> buildings,bool detailed,Func<Vector2,bool> exclude=null)
        {
            var batches=new Batches();
            foreach(var building in buildings)
            {
                if(building?.footprint==null||building.footprint.Length<6||!Finite(building.@base)||!Finite(building.height)||building.height<=0||building.height>1500)continue;
                var outside=Normalize(building.footprint,false);if(outside.Count<3)continue;
                var centre=Vector2.zero;foreach(var p in outside)centre+=p;centre/=outside.Count;
                if(exclude!=null&&exclude(centre))continue;
                int style=((building.style%8)+8)%8;float datum=building.@base,top=datum+building.height;
                int storeys=Math.Min(96,Math.Max(1,building.storeys>0?building.storeys:(int)Math.Round(building.height/3.5f)));
                bool facadeDetail = detailed && !building.surveyedEnvelope;
                AddWalls(batches,outside,datum,building.height,style,facadeDetail,storeys);
                if(Finite(building.foundationDepth)&&building.foundationDepth>0)AddWalls(batches,outside,datum-building.foundationDepth,building.foundationDepth,style,false,1);
                if(building.cornices&&detailed)AddCornices(batches,outside,datum,building.height);
                if(building.holes!=null)foreach(var hole in building.holes)
                {var ring=Normalize(hole?.points,true);if(ring.Count>=3)AddWalls(batches,ring,datum,building.height,style,detailed,storeys);}
                // Supplied triangle coordinates preserve concavity and courtyards from GIS.
                var roof=building.roofTriangles;
                if(roof==null||roof.Length<6)
                {
                    if(building.holes?.Length>0)throw new InvalidDataException("A courtyard plan needs pre-triangulated roof coordinates: "+building.id);
                    roof=Triangulate(outside);
                }
                AddSlab(batches,roof,top,detailed ? .18f : .10f);
                if(facadeDetail)for(int floor=0;floor<storeys;floor++)AddSlab(batches,roof,datum+floor*building.height/storeys+.10f,.18f);
            }
            return batches.Finish();
        }
        static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        static List<Vector2> Normalize(float[] flat,bool hole)
        {
            var ring=new List<Vector2>();if(flat==null)return ring;
            for(int i=0;i+1<flat.Length;i+=2)
            {
                if(!Finite(flat[i])||!Finite(flat[i+1]))return new List<Vector2>();
                var p=new Vector2(flat[i],flat[i+1]);if(ring.Count==0||(ring[ring.Count-1]-p).sqrMagnitude>.000001f)ring.Add(p);
            }
            if(ring.Count>1&&(ring[0]-ring[ring.Count-1]).sqrMagnitude<.000001f)ring.RemoveAt(ring.Count-1);
            double area=0;for(int i=0;i<ring.Count;i++){var a=ring[i];var b=ring[(i+1)%ring.Count];area+=(double)a.x*b.y-(double)b.x*a.y;}
            if((area>0)==hole)ring.Reverse();return ring;
        }
        static void AddWalls(Batches batches,List<Vector2> ring,float datum,float height,int style,bool detailed,int storeys)
        {
            float pitch=height/storeys;
            for(int i=0;i<ring.Count;i++)
            {
                var a=ring[i];var b=ring[(i+1)%ring.Count];var delta=b-a;float length=delta.magnitude;if(length<.02f)continue;
                var direction=delta/length;var inward=new Vector2(-direction.y,direction.x)*.18f;
                Vector3 Point(float distance,float y,float depth=0)=>new(a.x+direction.x*distance+inward.x*depth,datum+y,a.y+direction.y*distance+inward.y*depth);
                void Quad(int kind,float left,float right,float low,float high,bool inside=false,float depth=0)
                {
                    if(right-left<.01f||high-low<.01f)return;
                    batches.Get(kind,kind==6?style:0,4).Quad(Point(left,low,depth),Point(right,low,depth),Point(right,high,depth),Point(left,high,depth),left,right,low,high,inside);
                }
                void Frame(float left,float right,float low,float high)
                {Quad(6,left,right,low,high);Quad(6,left,right,low,high,true,1);}
                if(!detailed||length<2||pitch<2.3f){Quad(6,0,length,0,height);continue;}
                int bays=Math.Min(128,Math.Max(1,(int)(length/2.8f)));float bay=length/bays;
                for(int floor=0;floor<storeys;floor++)
                {
                    float low=floor*pitch,high=(floor+1)*pitch,sill=low+.85f,lintel=high-.48f;
                    for(int n=0;n<bays;n++)
                    {
                        float left=n*bay,right=(n+1)*bay,inset=Math.Min(.48f,bay*.22f),wl=left+inset,wr=right-inset;
                        Frame(left,right,low,sill);Frame(left,right,lintel,high);Frame(left,wl,sill,lintel);Frame(wr,right,sill,lintel);
                        Quad(9,wl,wr,sill,lintel,depth:.5f);
                        // Solid reveal surfaces around the physically recessed glazing.
                        var corners=new[]{new Vector2(wl,sill),new Vector2(wr,sill),new Vector2(wr,lintel),new Vector2(wl,lintel)};
                        for(int c=0;c<4;c++)
                        {
                            var p=corners[c];var q=corners[(c+1)%4];
                            batches.Get(6,style,4).Quad(Point(p.x,p.y),Point(q.x,q.y),Point(q.x,q.y,1),Point(p.x,p.y,1),0,(q-p).magnitude,0,.18f);
                        }
                    }
                }
            }
        }
        static void AddSurface(Batches batches,float[] triangles,float y,int kind,Func<Vector2,bool> exclude)
        {
            if(triangles==null)return;
            for(int i=0;i+5<triangles.Length;i+=6)
            {
                var a=new Vector3(triangles[i],y,triangles[i+1]);var b=new Vector3(triangles[i+2],y,triangles[i+3]);var c=new Vector3(triangles[i+4],y,triangles[i+5]);
                if(!Finite(a.x)||!Finite(a.z)||!Finite(b.x)||!Finite(b.z)||!Finite(c.x)||!Finite(c.z))continue;
                // Keep boundary triangles unless fully covered; offline authored-mask
                // clipping provides exact edges, while this fallback must not create gaps.
                if(exclude!=null&&exclude(new Vector2(a.x,a.z))&&exclude(new Vector2(b.x,b.z))&&exclude(new Vector2(c.x,c.z))&&exclude(new Vector2((a.x+b.x+c.x)/3,(a.z+b.z+c.z)/3)))continue;
                float winding=(b.z-a.z)*(c.x-a.x)-(b.x-a.x)*(c.z-a.z);if(Math.Abs(winding)<.00001f)continue;if(winding<0)(b,c)=(c,b);
                batches.Get(kind,0,3).Triangle(a,b,c);
            }
        }
        static void AddCornices(Batches batches,List<Vector2> ring,float datum,float height)
        {
            foreach(float level in new[]{Math.Min(height*.46f,3.5f),height-.22f})
            for(int i=0;i<ring.Count;i++)
            {
                var p=ring[i];var q=ring[(i+1)%ring.Count];var delta=q-p;float length=delta.magnitude;if(length<2.4f)continue;
                var outward=new Vector2(delta.y,-delta.x)*(.12f/length);float low=datum+level,high=low+.11f;
                var a=new Vector3(p.x,low,p.y);var b=new Vector3(q.x,low,q.y);var c=new Vector3(q.x,high,q.y);var d=new Vector3(p.x,high,p.y);
                var offset=new Vector3(outward.x,0,outward.y);var draw=batches.Get(8,0,24);
                draw.Quad(a+offset,b+offset,c+offset,d+offset,0,length,low,high);
                draw.Quad(d+offset,c+offset,c,d,0,length,0,.12f);
                draw.Quad(b+offset,a+offset,a,b,0,length,0,.12f);
                draw.Quad(a,a+offset,d+offset,d,0,.12f,low,high);
            }
        }
        static void AddSlab(Batches batches,float[] triangles,float top,float depth)
        {
            for(int i=0;i+5<triangles.Length;i+=6)
            {
                var a=new Vector3(triangles[i],top,triangles[i+1]);var b=new Vector3(triangles[i+2],top,triangles[i+3]);var c=new Vector3(triangles[i+4],top,triangles[i+5]);
                if(!Finite(a.x)||!Finite(a.z)||!Finite(b.x)||!Finite(b.z)||!Finite(c.x)||!Finite(c.z))continue;
                float winding=(b.z-a.z)*(c.x-a.x)-(b.x-a.x)*(c.z-a.z);if(Math.Abs(winding)<.00001f)continue;
                if(winding<0)(b,c)=(c,b);
                batches.Get(7,0,6).Triangle(a,b,c);a.y-=depth;b.y-=depth;c.y-=depth;batches.Get(7,0,3).Triangle(a,c,b);
            }
        }
        static float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
        static float[] Triangulate(List<Vector2> points)
        {
            var remaining=new List<int>();for(int i=0;i<points.Count;i++)remaining.Add(i);var result=new List<float>();int guard=points.Count*points.Count;
            void Emit(Vector2 a,Vector2 b,Vector2 c){result.Add(a.x);result.Add(a.y);result.Add(b.x);result.Add(b.y);result.Add(c.x);result.Add(c.y);}
            while(remaining.Count>3&&guard-->0)
            {
                bool clipped=false;
                for(int i=0;i<remaining.Count;i++)
                {
                    int ia=remaining[(i+remaining.Count-1)%remaining.Count],ib=remaining[i],ic=remaining[(i+1)%remaining.Count];var a=points[ia];var b=points[ib];var c=points[ic];float cross=Cross(a,b,c);
                    if(Math.Abs(cross)<.00001f){remaining.RemoveAt(i);clipped=true;break;}if(cross<0)continue;
                    bool contains=false;foreach(int j in remaining){if(j==ia||j==ib||j==ic)continue;var p=points[j];if(Cross(a,b,p)>=-.00001f&&Cross(b,c,p)>=-.00001f&&Cross(c,a,p)>=-.00001f){contains=true;break;}}
                    if(contains)continue;Emit(a,b,c);remaining.RemoveAt(i);clipped=true;break;
                }
                if(!clipped)throw new InvalidDataException("Invalid/self-intersecting regional footprint; supply source roof triangulation.");
            }
            if(remaining.Count==3)Emit(points[remaining[0]],points[remaining[1]],points[remaining[2]]);return result.ToArray();
        }
    }
}
