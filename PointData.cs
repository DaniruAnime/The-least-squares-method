namespace LeastSquaresWinForms
{
    public sealed class PointData
    {
        public double X { get; private set; }
        public double Y { get; private set; }

        public PointData(double x, double y)
        {
            X = x;
            Y = y;
        }
    }
}
