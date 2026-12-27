using System;

namespace IronReliquary.Core
{
    /// <summary>
    /// Lightweight pure-C# 3D vector used inside IronReliquary.Core so simulation math
    /// runs deterministically in both Unity and standalone .NET unit tests.
    /// </summary>
    public readonly struct Vec3 : IEquatable<Vec3>
    {
        public float X { get; }
        public float Y { get; }
        public float Z { get; }

        public static readonly Vec3 Zero = new Vec3(0f, 0f, 0f);
        public static readonly Vec3 Up = new Vec3(0f, 1f, 0f);
        public static readonly Vec3 Forward = new Vec3(0f, 0f, 1f);

        public Vec3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float SqrMagnitude => (X * X) + (Y * Y) + (Z * Z);
        public float Magnitude => (float)Math.Sqrt(SqrMagnitude);

        public Vec3 Normalized
        {
            get
            {
                float mag = Magnitude;
                return mag > 1e-6f ? new Vec3(X / mag, Y / mag, Z / mag) : Zero;
            }
        }

        public static float Dot(Vec3 a, Vec3 b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

        public static float Distance(Vec3 a, Vec3 b) => (a - b).Magnitude;

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator *(Vec3 a, float scalar) => new Vec3(a.X * scalar, a.Y * scalar, a.Z * scalar);
        public static Vec3 operator *(float scalar, Vec3 a) => new Vec3(a.X * scalar, a.Y * scalar, a.Z * scalar);
        public static Vec3 operator /(Vec3 a, float scalar) => new Vec3(a.X / scalar, a.Y / scalar, a.Z / scalar);

        public bool Equals(Vec3 other) =>
            Math.Abs(X - other.X) < 1e-5f &&
            Math.Abs(Y - other.Y) < 1e-5f &&
            Math.Abs(Z - other.Z) < 1e-5f;

        public override bool Equals(object obj) => obj is Vec3 other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y, Z);
        public override string ToString() => $"({X:F2}, {Y:F2}, {Z:F2})";
    }
}
