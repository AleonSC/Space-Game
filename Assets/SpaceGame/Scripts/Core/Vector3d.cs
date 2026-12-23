using System;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>A Vector3 in double precision. Between planets a Vector3 would be off by many metres.</summary>
    [Serializable]
    public struct Vector3d
    {
        public double x, y, z;

        public Vector3d(double x, double y, double z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public double sqrMagnitude => x * x + y * y + z * z;
        public double magnitude => Math.Sqrt(sqrMagnitude);
        public Vector3d normalized
        {
            get
            {
                double length = magnitude;
                return length > 1e-12 ? this / length : default;
            }
        }

        public static double Dot(Vector3d a, Vector3d b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3d Cross(Vector3d a, Vector3d b) =>
            new Vector3d(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);

        /// <summary>Turns a vector around an axis of length 1.</summary>
        public static Vector3d Turn(Vector3d v, Vector3d axis, double radians)
        {
            double cos = Math.Cos(radians), sin = Math.Sin(radians);
            return v * cos + Cross(axis, v) * sin + axis * (Dot(axis, v) * (1.0 - cos));
        }

        public static Vector3d operator +(Vector3d a, Vector3d b) => new Vector3d(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3d operator -(Vector3d a, Vector3d b) => new Vector3d(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3d operator -(Vector3d a) => new Vector3d(-a.x, -a.y, -a.z);
        public static Vector3d operator *(Vector3d a, double k) => new Vector3d(a.x * k, a.y * k, a.z * k);
        public static Vector3d operator /(Vector3d a, double k) => new Vector3d(a.x / k, a.y / k, a.z / k);
        public static implicit operator Vector3d(Vector3 v) => new Vector3d(v.x, v.y, v.z);
        public static explicit operator Vector3(Vector3d v) => new Vector3((float)v.x, (float)v.y, (float)v.z);
    }
}
