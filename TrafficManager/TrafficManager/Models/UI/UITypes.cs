using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Colossal.UI.Binding;
using TrafficManager.Utils;
using UnityEngine;

namespace TrafficManager.Models.UI
{
    public static partial class UITypes
    {
        public struct Camera : IEquatable<Camera>, IJsonWritable
        {
            public float[] worldToCameraMatrix;
            public float[] projectionMatrix;
            public float nearClipPlane;
            public int screenWidth;
            public int screenHeight;
            public PixelRectValue pixelRect;

            public override bool Equals(object obj)
            {
                return obj is Camera camera && Equals(camera);
            }

            public bool Equals(Camera other)
            {
                return EqualityComparer<float[]>.Default.Equals(worldToCameraMatrix, other.worldToCameraMatrix)
                    && EqualityComparer<float[]>.Default.Equals(projectionMatrix, other.projectionMatrix)
                    && nearClipPlane == other.nearClipPlane
                    && screenWidth == other.screenWidth
                    && screenHeight == other.screenHeight
                    && EqualityComparer<PixelRectValue>.Default.Equals(pixelRect, other.pixelRect);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(worldToCameraMatrix, projectionMatrix, nearClipPlane, screenWidth, screenHeight, pixelRect);
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(worldToCameraMatrix));
                writer.Write(worldToCameraMatrix);
                writer.PropertyName(nameof(projectionMatrix));
                writer.Write(projectionMatrix);
                writer.PropertyName(nameof(nearClipPlane));
                writer.Write(nearClipPlane);
                writer.PropertyName(nameof(screenWidth));
                writer.Write(screenWidth);
                writer.PropertyName(nameof(screenHeight));
                writer.Write(screenHeight);
                writer.PropertyName(nameof(pixelRect));
                writer.Write(pixelRect);
                writer.TypeEnd();
            }

            public static bool operator ==(Camera left, Camera right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(Camera left, Camera right)
            {
                return !(left == right);
            }

            public static implicit operator Camera(UnityEngine.Camera camera)
            {
                return new Camera
                {
                    worldToCameraMatrix = ToRowMajorArray(camera.worldToCameraMatrix),
                    projectionMatrix = ToRowMajorArray(camera.projectionMatrix),
                    nearClipPlane = camera.nearClipPlane,
                    screenWidth = Screen.width,
                    screenHeight = Screen.height,
                    pixelRect = new PixelRectValue
                    {
                        x = camera.pixelRect.x,
                        y = camera.pixelRect.y,
                        width = camera.pixelRect.width,
                        height = camera.pixelRect.height,
                    },
                };
            }

            private static float[] ToRowMajorArray(Matrix4x4 matrix)
            {
                return
                [
                    matrix.m00,
                    matrix.m01,
                    matrix.m02,
                    matrix.m03,
                    matrix.m10,
                    matrix.m11,
                    matrix.m12,
                    matrix.m13,
                    matrix.m20,
                    matrix.m21,
                    matrix.m22,
                    matrix.m23,
                    matrix.m30,
                    matrix.m31,
                    matrix.m32,
                    matrix.m33,
                ];
            }
        }

        public struct PixelRectValue : IEquatable<PixelRectValue>, IJsonWritable
        {
            public float x;
            public float y;
            public float width;
            public float height;

            public override bool Equals(object obj)
            {
                return obj is PixelRectValue value && Equals(value);
            }

            public bool Equals(PixelRectValue other)
            {
                return x == other.x && y == other.y && width == other.width && height == other.height;
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(x, y, width, height);
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(x));
                writer.Write(x);
                writer.PropertyName(nameof(y));
                writer.Write(y);
                writer.PropertyName(nameof(width));
                writer.Write(width);
                writer.PropertyName(nameof(height));
                writer.Write(height);
                writer.TypeEnd();
            }

            public static bool operator ==(PixelRectValue left, PixelRectValue right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(PixelRectValue left, PixelRectValue right)
            {
                return !(left == right);
            }
        }
    }
}
