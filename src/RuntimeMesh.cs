using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace SamuraiArmorPrototype
{
    internal static class RuntimeMesh
    {
        internal static Mesh ReadDisplay(Stream stream, string name)
        {
            using (var reader = new BinaryReader(stream))
            {
                int magic = reader.ReadInt32(), count = reader.ReadInt32();
                if (magic != 0x53414D44 || count < 3 || count % 3 != 0 || count > 65000)
                    throw new InvalidDataException("Invalid compact armor mesh");
                var positions = new Vector3[count];
                var normals = new Vector3[count];
                var uv = new Vector2[count];
                var indices = new int[count];
                for (int i = 0; i < count; i++)
                {
                    positions[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                    normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    indices[i] = i;
                }
                var mesh = new Mesh { name = name, vertices = positions, uv = uv, normals = normals, triangles = indices };
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        internal static Mesh Read(Stream stream, string name)
        {
            using (var reader = new BinaryReader(stream))
            {
                int magic = reader.ReadInt32(), version = reader.ReadInt32();
                if (magic != 0x53414D32 || version < 1 || version > 3)
                    throw new InvalidDataException("Unknown armor mesh format");
                int count = reader.ReadInt32(), boneCount = reader.ReadInt32();
                bool indexed = version == 3;
                int indexCount = indexed ? reader.ReadInt32() : count;
                int limit = indexed ? 600000 : 65000;
                if (count < 3 || count > limit || indexCount < count || indexCount > limit || indexCount % 3 != 0 || boneCount != 53)
                    throw new InvalidDataException("Invalid armor mesh counts");
                var binds = new Matrix4x4[boneCount];
                for (int i = 0; i < boneCount; i++)
                    for (int row = 0; row < 4; row++)
                        for (int col = 0; col < 4; col++) binds[i][row, col] = reader.ReadSingle();
                var vertices = new Vector3[count];
                var uv = new Vector2[count];
                var weights = new BoneWeight[count];
                var triangles = new int[indexCount];
                var normals = version >= 2 ? new Vector3[count] : null;
                for (int i = 0; i < count; i++)
                {
                    vertices[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                    weights[i] = new BoneWeight
                    {
                        boneIndex0 = reader.ReadInt32(), boneIndex1 = reader.ReadInt32(),
                        boneIndex2 = reader.ReadInt32(), boneIndex3 = reader.ReadInt32(),
                        weight0 = reader.ReadSingle(), weight1 = reader.ReadSingle(),
                        weight2 = reader.ReadSingle(), weight3 = reader.ReadSingle()
                    };
                    if (normals != null)
                        normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                }
                for (int i = 0; i < triangles.Length; i++)
                {
                    int index = indexed ? reader.ReadInt32() : i;
                    if ((uint)index >= (uint)count) throw new InvalidDataException("Armor mesh index is out of range");
                    triangles[i] = index;
                }
                var mesh = new Mesh { name = name, indexFormat = count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16,
                    vertices = vertices, uv = uv,
                    triangles = triangles, bindposes = binds, boneWeights = weights };
                if (normals == null) mesh.RecalculateNormals();
                else mesh.normals = normals;
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
