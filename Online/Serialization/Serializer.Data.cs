using Newtonsoft.Json.Linq;
using System;
using RWCustom;
using System.Collections.Generic;
using UnityEngine;
using static RainMeadow.Serializer;

namespace RainMeadow
{
    public partial class Serializer
    {

        public void Serialize(ref byte data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting) writer.Write(data);
            if (IsReading) data = reader.ReadByte();
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref byte[] data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Length);
                writer.Write(data);
            }
            if (IsReading)
            {
                data = reader.ReadBytes(reader.ReadByte());
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeLongArray(ref byte[] data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((ushort)data.Length);
                writer.Write(data);
            }
            if (IsReading)
            {
                data = reader.ReadBytes(reader.ReadUInt16());
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref List<byte> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                for (int i = 0; i < data.Count; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new(count);
                for (int i = 0; i < count; i++)
                {
                    data.Add(reader.ReadByte());
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref sbyte data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting) writer.Write(data);
            if (IsReading) data = reader.ReadSByte();
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref sbyte[] data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Length);
                for (int i = 0; i < data.Length; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                data = new sbyte[reader.ReadByte()];
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] = reader.ReadSByte();
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref List<sbyte> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                for (int i = 0; i < data.Count; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new(count);
                for (int i = 0; i < count; i++)
                {
                    data.Add(reader.ReadSByte());
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref ushort data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting) writer.Write(data);
            if (IsReading) data = reader.ReadUInt16();
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref ushort[] data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Length);
                for (int i = 0; i < data.Length; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                data = new ushort[reader.ReadByte()];
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] = reader.ReadUInt16();
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref List<ushort> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                for (int i = 0; i < data.Count; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new(count);
                for (int i = 0; i < count; i++)
                {
                    data.Add(reader.ReadUInt16());
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref short data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting) writer.Write(data);
            if (IsReading) data = reader.ReadInt16();
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref short[] data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Length);
                for (int i = 0; i < data.Length; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                data = new short[reader.ReadByte()];
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] = reader.ReadInt16();
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref List<short> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                for (int i = 0; i < data.Count; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new(count);
                for (int i = 0; i < count; i++)
                {
                    data.Add(reader.ReadInt16());
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref int data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting) writer.Write(data);
            if (IsReading) data = reader.ReadInt32();
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref int[] data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Length);
                for (int i = 0; i < data.Length; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                data = new int[reader.ReadByte()];
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] = reader.ReadInt32();
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref List<int> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                for (int i = 0; i < data.Count; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new(count);
                for (int i = 0; i < count; i++)
                {
                    data.Add(reader.ReadInt32());
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref uint data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting) writer.Write(data);
            if (IsReading) data = reader.ReadUInt32();
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref uint[] data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Length);
                for (int i = 0; i < data.Length; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                data = new uint[reader.ReadByte()];
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] = reader.ReadUInt32();
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref List<uint> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                for (int i = 0; i < data.Count; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new(count);
                for (int i = 0; i < count; i++)
                {
                    data.Add(reader.ReadUInt32());
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref bool data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting) writer.Write(data);
            if (IsReading) data = reader.ReadBoolean();
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref bool[] data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Length);
                byte hold = 0;
                for (int i = 0; i < data.Length; i++)
                {
                    if (data[i]) hold |= (byte)(1 << (i % sizeof(byte)));
                    if ((i + 1) % sizeof(byte) == 0)
                    {
                        writer.Write(hold);
                        hold = 0;
                    }
                }
                if (data.Length % sizeof(byte) != 0)
                    writer.Write(hold);
            }
            if (IsReading)
            {
                data = new bool[reader.ReadByte()];
                byte hold = 0;
                for (int i = 0; i < data.Length; i++)
                {
                    if (i % sizeof(byte) == 0)
                        hold = reader.ReadByte();
                    data[i] = (hold & (byte)(1 << (i % sizeof(byte)))) != 0;
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref List<bool> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                for (int i = 0; i < data.Count; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new(count);
                for (int i = 0; i < count; i++)
                {
                    data.Add(reader.ReadBoolean());
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref ulong data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting) writer.Write(data);
            if (IsReading) data = reader.ReadUInt64();
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref ulong[] data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Length);
                for (int i = 0; i < data.Length; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                data = new ulong[reader.ReadByte()];
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] = reader.ReadUInt64();
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref List<ulong> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                for (int i = 0; i < data.Count; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new(count);
                for (int i = 0; i < count; i++)
                {
                    data.Add(reader.ReadUInt64());
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref float data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting) writer.Write(data);
            if (IsReading) data = reader.ReadSingle();
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref float[] data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Length);
                for (int i = 0; i < data.Length; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                data = new float[reader.ReadByte()];
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] = reader.ReadSingle();
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref List<float> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                for (int i = 0; i < data.Count; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new(count);
                for (int i = 0; i < count; i++)
                {
                    data.Add(reader.ReadSingle());
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeHalf(ref float data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting) writer.Write(Mathf.FloatToHalf(data));
            if (IsReading) data = Mathf.HalfToFloat(reader.ReadUInt16());
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeHalf(ref float[] data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Length);
                for (int i = 0; i < data.Length; i++)
                {
                    writer.Write(Mathf.FloatToHalf(data[i]));
                }
            }
            if (IsReading)
            {
                data = new float[reader.ReadByte()];
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] = Mathf.HalfToFloat(reader.ReadUInt16());
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeHalf(ref List<float> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                for (int i = 0; i < data.Count; i++)
                {
                    writer.Write(Mathf.FloatToHalf(data[i]));
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new(count);
                for (int i = 0; i < count; i++)
                {
                    data.Add(Mathf.HalfToFloat(reader.ReadUInt16()));
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref string data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting) writer.Write(data);
            if (IsReading) data = reader.ReadString();
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeNullable(ref string data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write(data != null);
                if (data != null)
                {
                    writer.Write(data);
                }
            }
            if (IsReading)
            {
                if (reader.ReadBoolean())
                {
                    data = reader.ReadString();
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref string[] data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Length);
                for (int i = 0; i < data.Length; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                data = new string[reader.ReadByte()];
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] = reader.ReadString();
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref List<string> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                for (int i = 0; i < data.Count; i++)
                {
                    writer.Write(data[i]);
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new(count);
                for (int i = 0; i < count; i++)
                {
                    data.Add(reader.ReadString());
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeNullable(ref List<string> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write(data != null);
                if (data != null)
                {
                    writer.Write((byte)data.Count);
                    for (int i = 0; i < data.Count; i++)
                    {
                        writer.Write(data[i]);
                    }
                }
            }
            if (IsReading)
            {
                if (reader.ReadBoolean())
                {
                    var count = reader.ReadByte();
                    data = new(count);
                    for (int i = 0; i < count; i++)
                    {
                        data.Add(reader.ReadString());
                    }
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }


        // Todo make Half version for these as well see SerializeHalf(float)
        public void Serialize(ref Vector2 data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write(data.x);
                writer.Write(data.y);
            }
            if (IsReading)
            {
                data.x = reader.ReadSingle();
                data.y = reader.ReadSingle();
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeNullable(ref Vector2? data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write(data.HasValue);
                if (data.HasValue)
                {
                    writer.Write(data.Value.x);
                    writer.Write(data.Value.y);
                }
            }
            if (IsReading)
            {
                if (reader.ReadBoolean())
                {
                    data = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref List<Vector2> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                for (int i = 0; i < data.Count; i++)
                {
                    writer.Write(data[i].x);
                    writer.Write(data[i].y);
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new(count);
                for (int i = 0; i < count; i++)
                {
                    float x = reader.ReadSingle();
                    float y = reader.ReadSingle();
                    data.Add(new Vector2(x, y));
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref Vector2[] data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Length);
                for (int i = 0; i < data.Length; i++)
                {
                    writer.Write(data[i].x);
                    writer.Write(data[i].y);
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new Vector2[count];
                for (int i = 0; i < count; i++)
                {
                    float x = reader.ReadSingle();
                    float y = reader.ReadSingle();
                    data[i] = new Vector2(x, y);
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeHalf(ref Vector2 data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write(Mathf.FloatToHalf(data.x));
                writer.Write(Mathf.FloatToHalf(data.y));
            }
            if (IsReading)
            {
                data.x = Mathf.HalfToFloat(reader.ReadUInt16());
                data.y = Mathf.HalfToFloat(reader.ReadUInt16());
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeHalfNullable(ref Vector2? data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write(data.HasValue);
                if (data.HasValue)
                {
                    writer.Write(Mathf.FloatToHalf(data.Value.x));
                    writer.Write(Mathf.FloatToHalf(data.Value.y));
                }
            }
            if (IsReading)
            {
                if (reader.ReadBoolean())
                {
                    data = new Vector2(Mathf.HalfToFloat(reader.ReadUInt16()), Mathf.HalfToFloat(reader.ReadUInt16()));
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeHalf(ref List<Vector2> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                for (int i = 0; i < data.Count; i++)
                {
                    writer.Write(Mathf.FloatToHalf(data[i].x));
                    writer.Write(Mathf.FloatToHalf(data[i].y));
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new(count);
                for (int i = 0; i < count; i++)
                {
                    float x = Mathf.HalfToFloat(reader.ReadUInt16());
                    float y = Mathf.HalfToFloat(reader.ReadUInt16());
                    data.Add(new Vector2(x, y));
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeHalf(ref Vector2[] data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Length);
                for (int i = 0; i < data.Length; i++)
                {
                    writer.Write(Mathf.FloatToHalf(data[i].x));
                    writer.Write(Mathf.FloatToHalf(data[i].y));
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new Vector2[count];
                for (int i = 0; i < count; i++)
                {
                    float x = Mathf.HalfToFloat(reader.ReadUInt16());
                    float y = Mathf.HalfToFloat(reader.ReadUInt16());
                    data[i] = new Vector2(x, y);
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        // We cast to shorts as we assume that
        // all IntVector2 represent tile coordinates.
        // Sorry if this caused a bug, yell at DevLope and Henpemaz.
        public void Serialize(ref IntVector2 data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((short)data.x);
                writer.Write((short)data.y);
            }
            if (IsReading)
            {
                data.x = reader.ReadInt16();
                data.y = reader.ReadInt16();
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        // We cast to shorts as we assume that
        // all IntVector2 represent tile coordinates.
        // Sorry if this caused a bug, yell at DevLope and Henpemaz.
        public void Serialize(ref List<IntVector2> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                for (int i = 0; i < data.Count; i++)
                {
                    writer.Write((short)data[i].x);
                    writer.Write((short)data[i].y);
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new(count);
                for (int i = 0; i < count; i++)
                {
                    short x = reader.ReadInt16();
                    short y = reader.ReadInt16();
                    data.Add(new IntVector2(x, y));
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }
        // We cast to shorts as we assume that
        // all IntVector2 represent tile coordinates.
        // Sorry if this caused a bug, yell at DevLope and Henpemaz.
        public void SerializeNullable(ref IntVector2? data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write(data.HasValue);
                if (data.HasValue)
                {
                    writer.Write((short)data.Value.x);
                    writer.Write((short)data.Value.y);
                }
            }
            if (IsReading)
            {
                if (reader.ReadBoolean())
                {
                    data = new IntVector2(reader.ReadInt16(), reader.ReadInt16());
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeRGB(ref Color data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)(data.r * 255));
                writer.Write((byte)(data.g * 255));
                writer.Write((byte)(data.b * 255));
            }
            if (IsReading)
            {
                data.r = reader.ReadByte() / 255f;
                data.g = reader.ReadByte() / 255f;
                data.b = reader.ReadByte() / 255f;
                data.a = 1f;
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeRGBNullable(ref Color? data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write(data.HasValue);
                if (data.HasValue)
                {
                    writer.Write((byte)(data.Value.r * 255));
                    writer.Write((byte)(data.Value.g * 255));
                    writer.Write((byte)(data.Value.b * 255));
                }
            }
            if (IsReading)
            {
                if (reader.ReadBoolean())
                {
                    data = new Color(reader.ReadByte() / 255f, reader.ReadByte() / 255f, reader.ReadByte() / 255f);
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeRGB(ref Color[] data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Length);
                for (int i = 0; i < data.Length; i++)
                {
                    writer.Write((byte)(data[i].r * 255));
                    writer.Write((byte)(data[i].g * 255));
                    writer.Write((byte)(data[i].b * 255));
                }
            }
            if (IsReading)
            {
                data = new Color[reader.ReadByte()];
                for (int i = 0; i < data.Length; i++)
                {
                    data[i].r = reader.ReadByte() / 255f;
                    data[i].g = reader.ReadByte() / 255f;
                    data[i].b = reader.ReadByte() / 255f;
                    data[i].a = 1f;
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }


        public void Serialize(ref WorldCoordinate pos)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((short)pos.room);
                writer.Write((short)pos.x);
                writer.Write((short)pos.y);
                writer.Write((short)pos.abstractNode);
            }
            if (IsReading)
            {
                pos = new WorldCoordinate()
                {
                    room = reader.ReadInt16(),
                    x = reader.ReadInt16(),
                    y = reader.ReadInt16(),
                    abstractNode = reader.ReadInt16(),
                };
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeNullable(ref WorldCoordinate? pos)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write(pos.HasValue);
                if (pos.HasValue)
                {
                    writer.Write((short)pos.Value.room);
                    writer.Write((short)pos.Value.x);
                    writer.Write((short)pos.Value.y);
                    writer.Write((short)pos.Value.abstractNode);
                }
            }
            if (IsReading)
            {
                if (reader.ReadBoolean())
                {
                    pos = new WorldCoordinate()
                    {
                        room = reader.ReadInt16(),
                        x = reader.ReadInt16(),
                        y = reader.ReadInt16(),
                        abstractNode = reader.ReadInt16(),
                    };
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref Dictionary<string, bool> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                if (data is null)
                {
                    writer.Write((byte)0);
                }
                else
                {
                    writer.Write((byte)data.Count);
                    foreach (var kvp in data)
                    {
                        writer.Write(kvp.Key);
                        writer.Write(kvp.Value);
                    }
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new Dictionary<string, bool>(count);
                for (int i = 0; i < count; i++)
                {
                    var key = reader.ReadString();
                    var value = reader.ReadBoolean();
                    data.Add(key, value);
                }

            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref Dictionary<string, float> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                if (data is null)
                {
                    writer.Write((byte)0);
                }
                else
                {
                    writer.Write((byte)data.Count);
                    foreach (var kvp in data)
                    {
                        writer.Write(kvp.Key);
                        writer.Write(kvp.Value);
                    }
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new Dictionary<string, float>(count);
                for (int i = 0; i < count; i++)
                {
                    var key = reader.ReadString();
                    var value = reader.ReadSingle();
                    data.Add(key, value);
                }

            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref Dictionary<string, int> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                if (data is null)
                {
                    writer.Write((byte)0);
                }
                else
                {
                    writer.Write((byte)data.Count);
                    foreach (var kvp in data)
                    {
                        writer.Write(kvp.Key);
                        writer.Write(kvp.Value);
                    }
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new Dictionary<string, int>(count);
                for (int i = 0; i < count; i++)
                {
                    var key = reader.ReadString();
                    var value = reader.ReadInt32();
                    data.Add(key, value);
                }

            }
        }
        public void Serialize(ref Dictionary<string, string> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                if (data is null)
                {
                    writer.Write((byte)0);
                }
                else
                {
                    writer.Write((byte)data.Count);
                    foreach (var kvp in data)
                    {
                        writer.Write(kvp.Key);
                        writer.Write(kvp.Value);
                    }
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new Dictionary<string, string>(count);
                for (int i = 0; i < count; i++)
                {
                    var key = reader.ReadString();
                    var value = reader.ReadString();
                    data.Add(key, value);
                }

            }
        }
        public void Serialize(ref Dictionary<int, List<string>> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                if (data is null)
                {
                    writer.Write((byte)0);
                }
                else
                {
                    writer.Write((byte)data.Count);
                    foreach (var kvp in data)
                    {
                        writer.Write(kvp.Key);
                        writer.Write((byte)kvp.Value.Count);
                        for (int i = 0; i < kvp.Value.Count; i++)
                        {

                            writer.Write(kvp.Value[i].ToString());
                        }
                    }
                }
            }
            if (IsReading)
            {
                var dictCount = reader.ReadByte();
                if (dictCount == 0)
                {
                    data = new Dictionary<int, List<string>>();
                }
                else
                {
                    data = new Dictionary<int, List<string>>(dictCount);
                    for (int i = 0; i < dictCount; i++)
                    {
                        var key = reader.ReadInt32();
                        var listCount = reader.ReadByte();
                        var value = new List<string>(listCount);

                        for (int j = 0; j < listCount; j++)
                        {
                            value.Add(reader.ReadString());

                        }
                        data.Add(key, new List<string>(value));
                    }
                }
            }
        }
         public void Serialize(ref Dictionary<int, int> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                if (data is null)
                {
                    writer.Write((byte)0);
                }
                else
                {
                    writer.Write((byte)data.Count);
                    foreach (var kvp in data)
                    {
                        writer.Write(kvp.Key);
                        writer.Write(kvp.Value);
                    }
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new Dictionary<int, int>(count);
                for (int i = 0; i < count; i++)
                {
                    var key = reader.ReadInt32();
                    var value = reader.ReadInt32();
                    data.Add(key, value);
                }

            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref Color data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write(data.r);
                writer.Write(data.g);
                writer.Write(data.b);
                writer.Write(data.a);
            }
            if (IsReading)
            {
                data.r = reader.ReadSingle();
                data.g = reader.ReadSingle();
                data.b = reader.ReadSingle();
                data.a = reader.ReadSingle();
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref Dictionary<ushort, ushort[]> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                if (data is null)
                {
                    writer.Write((byte)0);
                }
                else
                {
                    writer.Write((byte)data.Count);
                    foreach (var kvp in data)
                    {
                        writer.Write(kvp.Key);
                        writer.Write((byte)kvp.Value.Length);
                        for (int i = 0; i < kvp.Value.Length; i++)
                        {
                            writer.Write(kvp.Value[i]);
                        }
                    }
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new Dictionary<ushort, ushort[]>(count);
                for (int i = 0; i < count; i++)
                {
                    var key = reader.ReadUInt16();
                    var value = new ushort[reader.ReadByte()];
                    for (int j = 0; j < value.Length; j++)
                    {
                        value[j] = reader.ReadUInt16();
                    }
                    data.Add(key, value);
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }
        public void Serialize(ref Dictionary<ushort, int> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                if (data is null)
                {
                    writer.Write((byte)0);
                }
                else
                {
                    writer.Write((byte)data.Count);
                    foreach (var kvp in data)
                    {
                        writer.Write(kvp.Key);
                        writer.Write(kvp.Value);
                    }
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new Dictionary<ushort, int>(count);
                for (int i = 0; i < count; i++)
                {
                    var key = reader.ReadUInt16();
                    var value = reader.ReadInt32();
                    data.Add(key, value);
                }

            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref List<KeyValuePair<ushort, byte>> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                foreach (var kvp in data)
                {
                    writer.Write(kvp.Key);
                    writer.Write(kvp.Value);
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new List<KeyValuePair<ushort, byte>>(count);
                for (int i = 0; i < count; i++)
                {
                    var key = reader.ReadUInt16();
                    var value = reader.ReadByte();
                    data.Add(new KeyValuePair<ushort, byte>(key, value));
                }

            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref List<KeyValuePair<byte, ushort>> data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write((byte)data.Count);
                foreach (var kvp in data)
                {
                    writer.Write(kvp.Key);
                    writer.Write(kvp.Value);
                }
            }
            if (IsReading)
            {
                var count = reader.ReadByte();
                data = new List<KeyValuePair<byte, ushort>>(count);
                for (int i = 0; i < count; i++)
                {
                    var key = reader.ReadByte();
                    var value = reader.ReadUInt16();
                    data.Add(new KeyValuePair<byte, ushort>(key, value));
                }

            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize(ref Counter counter)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write(counter.min);
                writer.Write(counter.max);
                writer.Write(counter.counter);
                writer.Write(counter.countsUp);
                writer.Write(counter.needReset);
            }
            if (IsReading)
            {
                counter.min = reader.ReadInt32();
                counter.max = reader.ReadInt32();
                counter.counter = reader.ReadInt32();
                counter.countsUp = reader.ReadBoolean();
                counter.needReset = reader.ReadBoolean();

            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeEvenlyCut(ref float data, float min, float max, NumPrecision precision)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                if (precision == NumPrecision.Byte)
                    writer.Write(Utils.FloatToEvenlyCut8Bits(data, min, max));
                else if (precision == NumPrecision.Short)
                    writer.Write(Utils.FloatToEvenlyCut16Bits(data, min, max));
            }
            if (IsReading)
            {
                if (precision == NumPrecision.Byte)
                    data = Utils.EvenCutToFloat(reader.ReadByte(), min, max);
                else if (precision == NumPrecision.Short)
                    data = Utils.EvenCutToFloat(reader.ReadUInt16(), min, max);
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }
        public void SerializeEvenlyCutNullable(ref float? data, float min, float max, NumPrecision precision)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write(data.HasValue);
                if (data.HasValue)
                {
                    if (precision == NumPrecision.Byte)
                        writer.Write(Utils.FloatToEvenlyCut8Bits(data.Value, min, max));
                    else if (precision == NumPrecision.Short)
                        writer.Write(Utils.FloatToEvenlyCut16Bits(data.Value, min, max));
                }
            }
            if (IsReading)
            {
                if (reader.ReadBoolean())
                {
                    if (precision == NumPrecision.Byte)
                        data = Utils.EvenCutToFloat(reader.ReadByte(), min, max);
                    else if (precision == NumPrecision.Short)
                        data = Utils.EvenCutToFloat(reader.ReadUInt16(), min, max);
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void SerializeVector(ref Vector2 data, AnglePrecision anglePrecisionLevel, NormPrecision normPrecisionLevel)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                if (normPrecisionLevel == NormPrecision.Short)
                    writer.Write(Mathf.FloatToHalf(data.magnitude));
                else if (normPrecisionLevel == NormPrecision.Byte)
                    writer.Write(Utils.PositiveFloatToByte(data.magnitude));
                
                if (anglePrecisionLevel == AnglePrecision.Byte)
                    writer.Write(Utils.UnitVectorTo8BitsAngle(data.normalized));
                else if (anglePrecisionLevel == AnglePrecision.Short)
                    writer.Write(Utils.UnitVectorTo16BitsAngle(data.normalized));
                else if (anglePrecisionLevel == AnglePrecision.Int)
                    writer.Write(Utils.UnitVectorTo32BitsAngle(data.normalized));
            }
            if (IsReading)
            {
                float norm = 1f;
                if (normPrecisionLevel == NormPrecision.Short)
                    norm = Mathf.HalfToFloat(reader.ReadUInt16());
                else if (normPrecisionLevel == NormPrecision.Byte)
                    norm = Utils.ByteToPositiveFloat(reader.ReadByte());

                if (anglePrecisionLevel == AnglePrecision.Byte)
                    data = Utils.EvenCutToUnitVector(reader.ReadByte()) * norm;
                else if (anglePrecisionLevel == AnglePrecision.Short)
                    data = Utils.EvenCutToUnitVector(reader.ReadUInt16()) * norm;
                else if (anglePrecisionLevel == AnglePrecision.Int)
                    data = Utils.EvenCutToUnitVector(reader.ReadUInt32()) * norm;
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }
        public void SerializeVectorNullable(ref Vector2? data, AnglePrecision anglePrecisionLevel, NormPrecision normPrecisionLevel)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                writer.Write(data.HasValue);
                if (data.HasValue)
                {
                    if (normPrecisionLevel == NormPrecision.Short)
                        writer.Write(Mathf.FloatToHalf(data.Value.magnitude));
                    else if (normPrecisionLevel == NormPrecision.Byte)
                        writer.Write(Utils.PositiveFloatToByte(data.Value.magnitude));
                    
                    if (anglePrecisionLevel == AnglePrecision.Byte)
                        writer.Write(Utils.UnitVectorTo8BitsAngle(data.Value.normalized));
                    else if (anglePrecisionLevel == AnglePrecision.Short)
                        writer.Write(Utils.UnitVectorTo16BitsAngle(data.Value.normalized));
                    else if (anglePrecisionLevel == AnglePrecision.Int)
                        writer.Write(Utils.UnitVectorTo32BitsAngle(data.Value.normalized));
                }
            }
            if (IsReading)
            {
                if (reader.ReadBoolean())
                {
                    float norm = 1f;
                    if (normPrecisionLevel == NormPrecision.Short)
                        norm = Mathf.HalfToFloat(reader.ReadUInt16());
                    else if (normPrecisionLevel == NormPrecision.Byte)
                        norm = Utils.ByteToPositiveFloat(reader.ReadByte());

                    if (anglePrecisionLevel == AnglePrecision.Byte)
                        data = Utils.EvenCutToUnitVector(reader.ReadByte()) * norm;
                    else if (anglePrecisionLevel == AnglePrecision.Short)
                        data = Utils.EvenCutToUnitVector(reader.ReadUInt16()) * norm;
                    else if (anglePrecisionLevel == AnglePrecision.Int)
                        data = Utils.EvenCutToUnitVector(reader.ReadUInt32()) * norm;
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }

        public void Serialize7Bits(ref int data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                List<byte> packets = Utils.To7BitsPackets(data);
                for (int i = 0; i < packets.Count; i++)
                {
                    writer.Write(packets[i]);
                }
            }
            if (IsReading)
            {
                data = 0;
                int i = 0;
                bool readNext = true;
                bool negative = false;
                while (readNext)
                {
                    byte nextPacket = reader.ReadByte();
                    if (nextPacket >= 128) // it's the last one
                    {
                        nextPacket -= 128;
                        readNext = false;
                        if (nextPacket == 0) negative = true;
                    }
                    data += nextPacket * (int)Math.Pow(128, i);
                    i++;
                }
                if (negative) data *= -1;
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }
        public void Serialize7Bits(ref long data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                List<byte> packets = Utils.To7BitsPackets(data);
                for (int i = 0; i < packets.Count; i++)
                {
                    writer.Write(packets[i]);
                }
            }
            if (IsReading)
            {
                data = 0;
                int i = 0;
                bool readNext = true;
                bool negative = false;
                while (readNext)
                {
                    byte nextPacket = reader.ReadByte();
                    if (nextPacket >= 128) // it's the last one
                    {
                        nextPacket -= 128;
                        readNext = false;
                        if (nextPacket == 0) negative = true;
                    }
                    data += nextPacket * (long)Math.Pow(128, i);
                    i++;
                }
                if (negative) data *= -1;
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }
        public void Serialize7Bits(ref uint data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                List<byte> packets = Utils.To7BitsPackets(data);
                for (int i = 0; i < packets.Count; i++)
                {
                    writer.Write(packets[i]);
                }
            }
            if (IsReading)
            {
                data = 0;
                int i = 0;
                bool readNext = true;
                while (readNext)
                {
                    byte nextPacket = reader.ReadByte();
                    if (nextPacket >= 128) // it's the last one
                    {
                        nextPacket -= 128;
                        readNext = false;
                    }
                    data += nextPacket * (uint)Math.Pow(128, i);
                    i++;
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }
        public void Serialize7Bits(ref ulong data)
        {
#if TRACING
            long wasPos = this.Position;
#endif
            if (IsWriting)
            {
                List<byte> packets = Utils.To7BitsPackets(data);
                for (int i = 0; i < packets.Count; i++)
                {
                    writer.Write(packets[i]);
                }
            }
            if (IsReading)
            {
                data = 0;
                int i = 0;
                bool readNext = true;
                while (readNext)
                {
                    byte nextPacket = reader.ReadByte();
                    if (nextPacket >= 128) // it's the last one
                    {
                        nextPacket -= 128;
                        readNext = false;
                    }
                    data += nextPacket * (ulong)Math.Pow(128, i);
                    i++;
                }
            }
#if TRACING
            if (IsWriting) RainMeadow.Trace(this.Position - wasPos);
#endif
        }
    }
}
