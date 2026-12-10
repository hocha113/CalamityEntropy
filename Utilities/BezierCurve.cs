using System.Collections.Generic;

namespace CalamityEntropy.Utilities
{
    public struct BaseBezierCurveInfo(List<Vector2> rawPosList, List<float> rawRotList)
    {
        public List<Vector2> CurvePositionList = rawPosList;
        public List<float> CurveRotationList = rawRotList;
    }

    public static class BezierCurveHandler
    {
        /// <summary>按原始点与旋转列表生成二次贝塞尔平滑曲线</summary>
        public static BaseBezierCurveInfo GetValidBeizerCurvePow(List<Vector2> rawPositionList, List<float> rawRotationList, int drawPointTime = 3) {
            if (rawPositionList.Count < 2 || rawRotationList.Count < 2)
                return new BaseBezierCurveInfo(new List<Vector2>(rawPositionList), new List<float>(rawRotationList));
            List<Vector2> smoothPos = [];
            List<float> smoothRot = [];
            for (int i = 0; i < rawPositionList.Count - 1; i++) {
                Vector2 startPos = rawPositionList[i];
                Vector2 endPos = rawPositionList[i + 1];
                Vector2 controlPoint = CalculateControlPoint(rawPositionList, i);
                float rot0 = rawRotationList[i];
                float rot1 = rawRotationList[i + 1];
                //按最短弧长插值避免跨 pi 跳变
                float normalRot1 = rot1;
                float deltaRot = rot1 - rot0;
                if (deltaRot > MathHelper.Pi)
                    normalRot1 = rot0 + (deltaRot - MathHelper.TwoPi);
                else if (deltaRot < -MathHelper.Pi)
                    normalRot1 = rot0 + (deltaRot + MathHelper.TwoPi);
                for (int t = 0; t <= drawPointTime; t++) {
                    float progress = (float)t / drawPointTime;
                    Vector2 thePos = BezierCurve(startPos, controlPoint, endPos, progress);
                    float theRot = MathHelper.Lerp(rot0, normalRot1, progress);
                    theRot = MathHelper.WrapAngle(theRot);
                    smoothPos.Add(thePos);
                    smoothRot.Add(theRot);
                }
            }
            return new BaseBezierCurveInfo(smoothPos, smoothRot);
        }
        public static void GetValidBeizerCurvePow(List<Vector2> rawPositionList, List<float> rawRotationList, out List<Vector2> smoothPosList, out List<float> smoothRotList, int drawPointTime = 3) {
            BaseBezierCurveInfo bezierCurve = GetValidBeizerCurvePow(rawPositionList, rawRotationList, drawPointTime);
            smoothPosList = bezierCurve.CurvePositionList;
            smoothRotList = bezierCurve.CurveRotationList;

        }
        private static Vector2 BezierCurve(Vector2 startPos, Vector2 controlPos, Vector2 endPos, float t) {
            float u = 1 - t;
            return u * u * startPos + 2 * u * t * controlPos + t * t * endPos;
        }

        private static Vector2 CalculateControlPoint(List<Vector2> points, int index) {
            if (index == 0) {
                if (points.Count < 3) {
                    return points[index + 1] - (points[index + 1] - points[index]) * 0.25f;
                }
                else {
                    Vector2 nextNext = points[index + 2];
                    return points[index + 1] - (nextNext - points[index + 1]) * 0.25f;
                }
            }
            else if (index == points.Count - 2) {

                if (index - 1 < 0) {
                    return points[index] + (points[index + 1] - points[index]) * 0.25f;
                }
                else {
                    Vector2 prevPrev = points[index - 1];
                    return points[index] + (points[index] - prevPrev) * 0.25f;
                }
            }
            else {
                bool hasNextNext = index + 2 < points.Count;
                bool hasPrevPrev = index - 1 >= 0;

                Vector2 prev = hasPrevPrev ? points[index - 1] : points[index];
                Vector2 next = hasNextNext ? points[index + 2] : points[index + 1];
                return (points[index] + points[index + 1]) / 2f + (next - prev) * 0.1f;
            }
        }

    }
}