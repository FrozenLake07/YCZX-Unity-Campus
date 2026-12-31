using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;

// Import-time only. The same indexed vertices serve a round post and its flat
// end caps. Fit a smooth fan to the side; the surface shader rejects that fan
// on end caps. Polygon indices, collision meshes and vegetation are untouched.
internal static class ArcNormals177
{
    // Little endian RGBA keys (including the finish byte). Painted characters,
    // cut stone lettering, vegetation, print and decals are deliberately absent.
    static readonly HashSet<uint> Finishes = new HashSet<uint> {
        0x001B1813u,0x001C1B18u,0x001D1915u,0x00211C1Cu,0x0021241Du,0x00221A17u,0x00231F1Eu,0x00242B37u,
        0x00251D89u,0x00252626u,0x002628ABu,0x00271712u,0x0027337Au,0x00281D15u,0x00282627u,0x00292914u,
        0x00293860u,0x002A1A10u,0x002A2120u,0x002A3F76u,0x002B28C3u,0x002C33B4u,0x002D2622u,0x002E3D69u,
        0x002E3F6Bu,0x002F2B24u,0x00304B84u,0x003137BBu,0x00323234u,0x0032363Fu,0x00332150u,0x0033694Eu,
        0x00353117u,0x00353D88u,0x00354977u,0x00365398u,0x00373837u,0x00373D41u,0x00374B68u,0x00383534u,
        0x00393427u,0x00393E44u,0x003A4C81u,0x003B3E43u,0x003D3C36u,0x003F34CAu,0x004029A8u,0x0042403Cu,
        0x0042464Fu,0x00426094u,0x0042BD70u,0x00434121u,0x00454D54u,0x00464116u,0x004670BAu,0x0046ADE9u,
        0x00475863u,0x00484D4Du,0x00495873u,0x004A5154u,0x004B5C6Au,0x004C51ADu,0x004D532Bu,0x004D5962u,
        0x004D75BBu,0x004D83CFu,0x004F3825u,0x004F514Fu,0x004F5725u,0x004F577Fu,0x0050534Eu,0x0050B68Du,
        0x00555147u,0x005578B6u,0x00569BDBu,0x0058A0D1u,0x00596A74u,0x005A3F26u,0x005A6C74u,0x005E696Cu,
        0x005F625Au,0x00615E57u,0x0061749Fu,0x00617986u,0x00627038u,0x00649AC3u,0x00674315u,0x00686D73u,
        0x006B6157u,0x006B6B69u,0x006E685Cu,0x0070818Fu,0x007196C4u,0x0071CAE2u,0x00736B5Cu,0x0073A3CFu,
        0x007681AAu,0x00768692u,0x00776760u,0x007A7550u,0x007A807Fu,0x007B7C75u,0x007CADD6u,0x007E8A92u,
        0x007E99AAu,0x007E9AA5u,0x007F9AA8u,0x00808F87u,0x0080D6FBu,0x00878F91u,0x00879194u,0x0088653Eu,
        0x00889396u,0x008A959Bu,0x008C9699u,0x008D5021u,0x008F3523u,0x00908880u,0x0090999Cu,0x0096D6E8u,
        0x009DA4A1u,0x009DA5A7u,0x00A05414u,0x00A1A6B3u,0x00A29D99u,0x00A29F96u,0x00A6ACB3u,0x00A9A8ACu,
        0x00AAB1B7u,0x00ACBAC0u,0x00ADB3B9u,0x00ADC4D5u,0x00AE7E08u,0x00B2D7E8u,0x00BCC1C0u,0x00BE9F77u,
        0x00BEC9D0u,0x00BFC6C4u,0x00BFCAC9u,0x00C0CACFu,0x00C2CDCFu,0x00C2DBEAu,0x00C4B894u,0x00C7DFEEu,
        0x00C8D4D9u,0x00C9C5ADu,0x00C9D6D9u,0x00CDD4D6u,0x00CEE2EAu,0x00D0DEE3u,0x00D2DCDFu,0x00D39E65u,
        0x00D5F8FFu,0x00D6DCD8u,0x00DBE7E8u,0x00DCE6E7u,0x00DEEEEFu,0x00E1EAEDu,0x00E1EDF1u,0x00E4E0DDu,
        0x00E4E9E9u,0x00E7EEF2u,0x00E8ECEBu,0x00E9F0F3u,0x00EAF0F1u,0x00EBF2F2u,0x00EEF4F6u,0x00F4F5F5u,
        0x00F7FAFCu,0x00FEFEFFu,0x00FFFFFFu,0x038C97C3u,0x0428315Bu,0x042A3F76u,0x042E5186u,0x04304065u,
        0x0431374Bu,0x04313859u,0x04364356u,0x046888A4u,0x046F8FAAu,0x047499B3u,0x047CA5CDu,0x047DB7E6u,
        0x0499C4E8u,0x052F49A0u,0x053651AEu,0x053B505Du,0x08272C1Au,0x08272D32u,0x08282624u,0x082F3840u,
        0x08302C26u,0x08332D12u,0x08334E75u,0x08353224u,0x08385B6Fu,0x0839494Bu,0x08394D62u,0x083E3734u,
        0x08402718u,0x08404135u,0x0841515Du,0x08474D15u,0x08497396u,0x084B4846u,0x084B4946u,0x084B749Cu,
        0x084D4A42u,0x084E6D80u,0x085090B4u,0x08534912u,0x08545150u,0x08566064u,0x0856B7E6u,0x085D4C2Cu,
        0x085E93BCu,0x08636966u,0x08646556u,0x0864A3C2u,0x0868ACD6u,0x086B6D56u,0x086C787Du,0x08716620u,
        0x08717671u,0x08747875u,0x0874B9D7u,0x08766F65u,0x087AB3CEu,0x087E7D77u,0x08807F77u,0x08808D8Bu,
        0x08837F75u,0x08856445u,0x08908C89u,0x08959993u,0x0897ACB1u,0x089D9C96u,0x08A7AAA5u,0x08A7DEFFu,
        0x08A8ACACu,0x08ACACA7u,0x08AEB2B0u,0x08AEB5B4u,0x08AEB6B9u,0x08B0B8B8u,0x08B1AFAAu,0x08B1B5B6u,
        0x08B5ACA5u,0x08B9B8B1u,0x08B9B9B2u,0x08BAB6A8u,0x08BDBBB2u,0x08BEBCB4u,0x08BEC5C6u,0x08C1C2BBu,
        0x08C2BBADu,0x08CAD2D1u,0x08CBCAC5u,0x08CECCC8u,0x08DDDFDEu,0x08E1E6E3u,0x11379D63u,0x11389358u,
        0x113DB06Bu,0x114045BCu,0x1142ADDFu,0x1143AB63u,0x1149C770u,0x11633410u,0x118D8E84u,0x11918B55u,
        0x11968B05u,0x11A1A59Bu,0x11A56615u,0x11A6A89Fu,0x11D3D8D3u,0x11DD9C20u,0x11E5B53Eu,0xB43B28B5u,
        0xB44E7227u,0xB490482Eu,0xCA302A2Au,0xCA686162u,0xCA96948Fu,0xCAA15C28u,0xCAB3ACA9u,0xCADEDCDCu,
        0xCAE2DFDFu,0xCAECF1F1u,0xD2636765u,0xD2666764u,0xD2696D73u,0xD27B7B79u,0xD27F8685u,0xD2839397u,
        0xD2859195u,0xD28B9298u,0xD29EB1BAu,0xD29FA2A6u,0xD2A3A9ABu,0xD2AEC2CBu,0xD2B4B6B5u,0xD2B9BFC6u,
        0xD2BABCBAu,0xD2BECDD3u,0xD2C4CBCBu,0xD2C5D3D9u,0xD2C6C8C9u,0xD2C8D3D6u,0xD2CCDAE0u,0xDC443B30u,
        0xDC554942u,0xDC674D43u,0xDC767874u,0xDC796F85u,0xDC7B644Cu,0xDC7D8B95u,0xDC818C68u,0xDC8C90B6u,
        0xDCA1B9C5u,0xDCB6AA97u,0xDD303692u,0xDD3124ADu,0xDD394BE5u,0xDD44529Au,0xDD46A7E4u,0xDD4A3E33u,
        0xDD575342u,0xDD624425u,0xDD6A5F65u,0xDD6F634Bu,0xDD85704Au,0xDD92A3B9u,0xDD976729u,0xDD978B64u,
        0xDD9F8B7Cu,0xDDA5B4B4u,0xDDA9A996u,0xDDB8B7AFu,0xDDBAA3B5u,0xDDBBC5ADu,0xDDCEDFE6u,0xDDCFCCBBu,
        0xDDD5D7D5u,0xDDD5DED9u,0xDDD7DDDAu,0xDDD8E9EEu,0xDDDDDBD7u,0xDDDDDCDAu,0xDE494440u,0xDE4F4945u,
        0xDE5F828Fu,0xDE706C67u,0xDE716D65u,0xDE74716Du,0xDE748296u,0xDE78ABD1u,0xDE888988u,0xDE8B8B84u,
        0xDEAFC3CDu,0xDEB7C3C4u,0xDEB8B4AEu,0xDEBDBBB9u,0xDEBFC1BCu,0xDEC1BDB7u,0xDEC2C2BDu,0xDED5D7D2u,
        0xE01D1917u,0xE0292522u,0xE02A2322u,0xE02D2827u,0xE02D2B2Eu,0xE02F2D29u,0xE030343Cu,0xE0343132u,
        0xE0373130u,0xE037393Fu,0xE0383838u,0xE0393534u,0xE03B3633u,0xE0484041u,0xE0494445u,0xE04B45A9u,
        0xE055362Bu,0xE0594947u,0xE0654C46u,0xE06D5E59u,0xE0724E32u,0xE0848186u,0xE0C7E6F0u,
    };
    const float Adjacent = .747f;  // keep mitres, bevels and square edges
    const float Planar = .99986f;
    static float Corner(Vector3 a, Vector3 b, float area) =>
        (float)Math.Atan2(area, Vector3.Dot(a, b));
    static byte Encode(float n) => unchecked((byte)(int)Math.Round(Math.Max(-1f,Math.Min(1f,n))*127f));

    static Vector3 Blend(int head, int[] links, Vector3[] normals, float[] angles)
    {
        if(head<0 || links[head]<0) return default;
        // A shared cap centre can have hundreds of triangles. A coplanar
        // vertex should cost only a single traversal, including the pole test.
        Vector3 n0=normals[head/3], sum=default;
        float lo=1f;
        int count=0;
        for(int a=head;a>=0;a=links[a]){
            var n=normals[a/3];
            lo=Math.Min(lo,Vector3.Dot(n0,n));
            sum+=angles[a]*n;
            count++;
        }
        if(lo>Planar)return default;
        // Ordinary rounded shells, unbroken handrail rings and sphere poles.
        if(lo>=Adjacent && sum.LengthSquared()>.0001f){
            var axis=Vector3.Normalize(sum);
            bool safe=true;
            for(int a=head;a>=0;a=links[a])
                if(Vector3.Dot(axis,normals[a/3])<.927f){safe=false;break;}
            if(safe)return axis;
        }
        if(count>32)return default;

        // At a side/cap junction use the largest coherent group with real
        // variation. Corner angle weighting is invariant to a quad's diagonal.
        float best=0f;
        Vector3 winner=default;
        for(int a=head;a>=0;a=links[a]){
            var n=normals[a/3];
            float mass=0f, min=1f;
            sum=default;
            for(int b=head;b>=0;b=links[b]){
                Vector3 q=normals[b/3];
                float agree=Vector3.Dot(n,q);
                if(agree<Adjacent)continue;
                sum+=angles[b]*q;
                mass+=angles[b];
                min=Math.Min(min,agree);
            }
            if(min>Planar || mass<.21f || sum.LengthSquared()<.001f)continue;
            var avg=Vector3.Normalize(sum);
            // Prefer the mantle on turned rings whose chamfer shares the rim.
            float score=mass*(1f-.18f*Math.Abs(avg.Y));
            if(score<=best)continue;
            bool safe=true;
            for(int b=head;b>=0;b=links[b]){
                Vector3 q=normals[b/3];
                if(Vector3.Dot(n,q)>=Adjacent && Vector3.Dot(avg,q)<.927f){safe=false;break;}
            }
            if(safe){winner=avg;best=score;}
        }
        return winner;
    }

    // One optional signed four-byte stream. Skip whole groups with no arcs.
    public static byte[] Build(int layer, byte[] points, byte[] rgba, byte[] triangles, out int changed)
    {
        changed=0;
        if(layer!=0 && layer!=1 && layer!=2 && layer!=8 && layer!=21 && layer!=23 && layer!=24)
            return null;
        var colors=MemoryMarshal.Cast<byte,uint>(rgba.AsSpan());
        var v=MemoryMarshal.Cast<byte,Vector3>(points.AsSpan());
        var t=MemoryMarshal.Cast<byte,int>(triangles.AsSpan());
        bool any=false;
        uint last=0;
        for(int i=0;i<colors.Length;i++){
            uint value=colors[i];
            if(last==value)continue;
            last=value;
            if(Finishes.Contains(value)){any=true;break;}
        }
        if(!any)return null;
        var head=new int[v.Length];
        var links=new int[t.Length];
        var face=new Vector3[t.Length/3];
        var weight=new float[t.Length];
        for(int i=0;i<head.Length;i++)head[i]=-1;
        last=0;
        bool accept=false;
        for(int h=0;h<t.Length;h+=3){
            uint value=colors[t[h]];
            if(value!=last){last=value;accept=Finishes.Contains(last);}
            if(!accept)continue;
            var ab=v[t[h+1]]-v[t[h]];
            var ac=v[t[h+2]]-v[t[h]];
            var cross=Vector3.Cross(ab,ac);
            float area=cross.Length();
            if(area<=2e-7f)continue;
            face[h/3]=cross/area;
            for(int i=h;i<h+3;i++){
                int j=t[i];
                links[i]=head[j];head[j]=i;
            }
        }
        // Trigonometry is only needed at vertices with a non-flat pair.
        for(int j=0;j<head.Length;j++){
            int h=head[j];
            if(h<0)continue;
            var n=face[h/3];
            bool bent=false;
            for(int a=links[h];a>=0;a=links[a]){
                float d=Vector3.Dot(n,face[a/3]);
                if(d<=Planar && d>=Adjacent){bent=true;break;}
                if(d<Adjacent){ // The first incident face may be a cap.
                    for(int b=links[a];b>=0;b=links[b]){
                        float dot=Vector3.Dot(face[a/3],face[b/3]);
                        if(dot>=Adjacent && dot<=Planar){bent=true;break;}
                    }
                    if(bent)break;
                }
            }
            if(!bent){head[j]=-1;continue;}
            for(int a=h;a>=0;a=links[a]){
                int baseIndex=(a/3)*3;
                var e=v[t[baseIndex+(a+1)%3]]-v[j];
                var f=v[t[baseIndex+(a+2)%3]]-v[j];
                weight[a]=Corner(e,f,Vector3.Cross(e,f).Length());
            }
        }
        byte[] result=null;
        for(int j=0;j<head.Length;j++){
            if(head[j]<0)continue;
            var n=Blend(head[j],links,face,weight);
            if(n.LengthSquared()<.99f)continue;
            if(result==null)result=new byte[rgba.Length];
            int off=j*4;
            result[off]=Encode(n.X);
            result[off+1]=Encode(n.Y);
            result[off+2]=Encode(n.Z);
            // Negative sentinel distinguishes the data from the default (0,0,0,1).
            result[off+3]=129;
            changed++;
        }
        if(changed<5)return null;
        // Don't attach a large buffer to an entire crown or classroom for
        // the sake of one small fitting. Retain the stone landmarks even in
        // unusually large spatial cells shared with trees.
        if(changed*24<v.Length && v.Length>12000){
            int stones=0;
            for(int i=0;i<colors.Length;i++)
                if(result[i*4+3]!=0 && (colors[i]==0xD2B9BFC6u || colors[i]==0x00A1A6B3u ||
                    colors[i]==0x00ADB3B9u || colors[i]==0xD2C6C8C9u))stones++;
            if(stones<300)return null;
        }
        return result;
    }
}
