using ComputeSharp;
using Microsoft.Graphics.Canvas;
using Windows.Graphics.DirectX;

namespace Dustline;

static class SkyLight
{
    public static CanvasBitmap? Create(CanvasDevice device)
    {
#if WINDOWS_SHADER
        var gpu=GraphicsDevice.GetDefault();
        using var pixels=gpu.AllocateReadWriteBuffer<int>(1024*320);
        gpu.For(1024,320,new Curtains(pixels));
        byte[] bytes=new byte[pixels.Length*4];
        Buffer.BlockCopy(pixels.ToArray(),0,bytes,0,bytes.Length);
        return CanvasBitmap.CreateFromBytes(device,bytes,1024,320,DirectXPixelFormat.B8G8R8A8UIntNormalized);
#else
        return null;
#endif
    }
}

#if WINDOWS_SHADER
[ThreadGroupSize(DefaultThreadGroupSizes.XY)]
[GeneratedComputeShaderDescriptor]
readonly partial struct Curtains(ReadWriteBuffer<int> pixels) : IComputeShader
{
    public void Execute()
    {
        float x=ThreadIds.X/1024f;
        float y=ThreadIds.Y/320f;
        float light=0;
        for(int i=0;i<28;i++)
        {
            float u=x+y*.07f+i*.003f;
            float ribbon=.56f+.15f*Hlsl.Sin(u*13)+.08f*Hlsl.Sin(u*33)+.035f*Hlsl.Sin(u*83);
            float d=ribbon-y;
            light+=Hlsl.Exp(-Hlsl.Abs(d)*(d>0?7f:110f))*(.75f+.25f*Hlsl.Sin(u*522));
        }
        int a=(int)(light*5);
        pixels[ThreadIds.Y*1024+ThreadIds.X]=(a<<24)|((a/3)<<16)|(a<<8)|a;
    }
}
#endif
