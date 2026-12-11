namespace VIPProject.Puzzles
{
    /// <summary>Pure math for item inspection (no engine types, so it is unit-testable).</summary>
    public static class InspectMath
    {
        /// <summary>
        /// True when a face with outward normal (nx,ny,nz) points at a viewer in direction (vx,vy,vz) from it:
        /// the dot product of the two unit vectors is at least minDot (0.8 is about 37 degrees off axis).
        /// A zero-length normal or view vector is never facing.
        /// </summary>
        public static bool IsFacing(float nx, float ny, float nz, float vx, float vy, float vz, float minDot)
        {
            float nLen = (float)System.Math.Sqrt(nx * nx + ny * ny + nz * nz);
            float vLen = (float)System.Math.Sqrt(vx * vx + vy * vy + vz * vz);
            if (nLen < 1e-6f || vLen < 1e-6f) return false;

            float dot = (nx * vx + ny * vy + nz * vz) / (nLen * vLen);
            return dot >= minDot;
        }
    }
}
