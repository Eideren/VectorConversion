using System;
using System.Runtime.CompilerServices;
using System.Numerics;

public static class Test
{
    public static void Main()
    {
        Console.WriteLine(ConversionToByte(new Vector4(1,2,3,4)).Equals(new Byte4{ X = 1, Y = 2, Z = 3, W = 4 }));
    }

    public static Byte4 ConversionToByte(Vector4 input)
    {
        Convert<Vector4, float, VectorOfSingles, Byte4, byte, VectorOfBytes>(input, out var dst);
        return dst;
    }

    public static Vector2 ConversionToV2(Vector4 input)
    {
        Convert<Vector4, float, VectorOfSingles, Vector2, float, VectorOfSingles>(input, out var dst);
        return dst;
    }

    public static Vector2 ManualV2Conversion(Vector4 input)
    {
        return new Vector2{ X = input.X, Y = input.Y };
    }

    public static Byte4 ManualB4Conversion(Vector4 input)
    {
        return new Byte4{ X = (byte)input.X, Y = (byte)input.Y, Z = (byte)input.Z, W = (byte)input.W };
    }

    public static Vector4 NoConversion(Vector4 input)
    {
        Convert<Vector4, float, VectorOfSingles, Vector4, float, VectorOfSingles>(input, out var dst);
        return dst;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static unsafe void Convert<TSrc, TSrcComponent, TSrcConv, TDst, TDstComponent, TDstConv>(TSrc src, out TDst dst)
        where TDstConv : IVector<TDstComponent, TDst>, new()
        where TSrcConv : IVector<TSrcComponent, TSrc>, IFromConversion<TSrcComponent>, new()
        where TSrc : unmanaged
        where TDst : unmanaged
        where TSrcComponent : unmanaged
        where TDstComponent : unmanaged
    {
        // Fast paths, same vector, just assign
        if (typeof(TSrc) == typeof(TDst) && typeof(TSrcConv) == typeof(TDstConv))
        {
            Unsafe.SkipInit(out dst);
            Unsafe.As<TDst, TSrc>(ref dst) = src;
            return;
        }

        // Fast paths, same components, different sizes, assign and clip
        if (typeof(TSrcComponent) == typeof(TDstComponent) && typeof(TSrcConv) == typeof(TDstConv))
        {
            if (sizeof(TSrc) > sizeof(TDst))
            {
                dst = default;
                Unsafe.As<TDst, TSrc>(ref dst) = src;
            }
            else
            {
                dst = Unsafe.As<TSrc, TDst>(ref src);
            }
            return;
        }

        dst = default; // Safety; will be elided by the jit if this vector does not contain any other field besides those assigned below

        if (new TDstConv() is I1DVector<TDstComponent, TDst> v1)
            if (new TSrcConv() is I1DVector<TSrcComponent, TSrc> srcV1)
                TDstConv.AToB<TSrcComponent, TSrcConv>(srcV1.X(ref src), out v1.X(ref dst));
            else
                v1.X(ref dst) = default;

        if (new TDstConv() is I2DVector<TDstComponent, TDst> v2)
            if (new TSrcConv() is I2DVector<TSrcComponent, TSrc> srcV2)
                TDstConv.AToB<TSrcComponent, TSrcConv>(srcV2.Y(ref src), out v2.Y(ref dst));
            else
                v2.Y(ref dst) = default;

        if (new TDstConv() is I3DVector<TDstComponent, TDst> v3)
            if (new TSrcConv() is I3DVector<TSrcComponent, TSrc> srcV3)
                TDstConv.AToB<TSrcComponent, TSrcConv>(srcV3.Z(ref src), out v3.Z(ref dst));
            else
                v3.Z(ref dst) = default;

        if (new TDstConv() is I4DVector<TDstComponent, TDst> v4)
            if (new TSrcConv() is I4DVector<TSrcComponent, TSrc> srcV4)
                TDstConv.AToB<TSrcComponent, TSrcConv>(srcV4.W(ref src), out v4.W(ref dst));
            else
                v4.W(ref dst) = default;
                
    }
}

public interface IBaseConversion<TSource, TDest>
{
    public static abstract void Conv(in TSource src, out TDest dest);
}

public interface IFromConversion<T> :
    IBaseConversion<T, byte>,
    IBaseConversion<T, ushort>,
    IBaseConversion<T, short>,
    IBaseConversion<T, int>,
    IBaseConversion<T, uint>,
    IBaseConversion<T, Half>,
    IBaseConversion<T, float>,
    IBaseConversion<T, double>;

public interface ISemanticConversion<TValue>
{
    static abstract void AToB<TSource, TConv>(in TSource source, out TValue value) where TConv : IFromConversion<TSource>;
}

public interface IVector<TValue, TVec> : ISemanticConversion<TValue>
{
    public int Dimensions => 0;
}

public interface I1DVector<TValue, TVec> : IVector<TValue, TVec>
{
    int IVector<TValue, TVec>.Dimensions => 1;
    public ref TValue X(ref TVec vec);
}

public interface I2DVector<TValue, TVec> : I1DVector<TValue, TVec>
{
    int IVector<TValue, TVec>.Dimensions => 2;
    public ref TValue Y(ref TVec vec);
}

public interface I3DVector<TValue, TVec> : I2DVector<TValue, TVec>
{
    int IVector<TValue, TVec>.Dimensions => 3;
    public ref TValue Z(ref TVec vec);
}

public interface I4DVector<TValue, TVec> : I3DVector<TValue, TVec>
{
    int IVector<TValue, TVec>.Dimensions => 4;
    public ref TValue W(ref TVec vec);
}

public struct VectorOfSingles : I4DVector<float, Vector4>, I3DVector<float, Vector3>, I2DVector<float, Vector2>, IFromConversion<float>
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AToB<TSource, TConv>(in TSource source, out float value) where TConv : IFromConversion<TSource> => TConv.Conv(source, out value);
    public ref float X(ref Vector4 vec) => ref vec.X;
    public ref float Y(ref Vector4 vec) => ref vec.Y;
    public ref float Z(ref Vector4 vec) => ref vec.Z;
    public ref float W(ref Vector4 vec) => ref vec.W;
    public ref float X(ref Vector3 vec) => ref vec.X;
    public ref float Y(ref Vector3 vec) => ref vec.Y;
    public ref float Z(ref Vector3 vec) => ref vec.Z;
    public ref float X(ref Vector2 vec) => ref vec.X;
    public ref float Y(ref Vector2 vec) => ref vec.Y;
    public static void Conv(in float src, out byte dest) => dest = (byte)src;
    public static void Conv(in float src, out ushort dest) => dest = (ushort)src;
    public static void Conv(in float src, out short dest) => dest = (short)src;
    public static void Conv(in float src, out int dest) => dest = (int)src;
    public static void Conv(in float src, out uint dest) => dest = (uint)src;
    public static void Conv(in float src, out Half dest) => dest = (Half)src;
    public static void Conv(in float src, out float dest) => dest = src;
    public static void Conv(in float src, out double dest) => dest = src;
}

public struct Byte4
{
    public byte X, Y, Z, W;
}

public struct VectorOfBytes : I4DVector<byte, Byte4>, IFromConversion<byte>
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AToB<TSource, TConv>(in TSource source, out byte value) where TConv : IFromConversion<TSource> => TConv.Conv(source, out value);
    public ref byte X(ref Byte4 vec) => ref vec.X;
    public ref byte Y(ref Byte4 vec) => ref vec.Y;
    public ref byte Z(ref Byte4 vec) => ref vec.Z;
    public ref byte W(ref Byte4 vec) => ref vec.W;
    public static void Conv(in byte src, out byte dest) => dest = (byte)src;
    public static void Conv(in byte src, out ushort dest) => dest = (ushort)src;
    public static void Conv(in byte src, out short dest) => dest = (short)src;
    public static void Conv(in byte src, out int dest) => dest = (int)src;
    public static void Conv(in byte src, out uint dest) => dest = (uint)src;
    public static void Conv(in byte src, out Half dest) => dest = (Half)src;
    public static void Conv(in byte src, out float dest) => dest = src;
    public static void Conv(in byte src, out double dest) => dest = src;
}