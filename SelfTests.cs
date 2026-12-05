using System;
using System.Collections.Generic;
using System.Globalization;

namespace LeastSquaresWinForms
{
    internal static class SelfTests
    {
        public static int Run()
        {
            int failures = 0;
            failures += RunTest("linear fit", TestLinearFit);
            failures += RunTest("quadratic fit", TestQuadraticFit);
            failures += RunTest("CSV import", TestCsvImport);
            failures += RunTest("rank detection", TestRankDetection);
            Console.WriteLine(failures == 0 ? "All self-tests passed." : "Self-test failures: " + failures);
            return failures == 0 ? 0 : 1;
        }

        private static int RunTest(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("[OK] " + name);
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("[FAIL] " + name + ": " + ex.Message);
                return 1;
            }
        }

        private static void TestLinearFit()
        {
            List<PointData> points = new List<PointData>();
            for (int i = -4; i <= 4; i++)
                points.Add(new PointData(i, 2.5 + 3.25 * i));
            PolynomialModel model = LeastSquaresSolver.Fit(points, 1);
            AssertNear(model.Coefficients[0], 2.5, 1e-10, "a0");
            AssertNear(model.Coefficients[1], 3.25, 1e-10, "a1");
            AssertNear(model.RootMeanSquaredError, 0.0, 1e-10, "RMSE");
        }

        private static void TestQuadraticFit()
        {
            List<PointData> points = new List<PointData>();
            for (int i = -5; i <= 5; i++)
                points.Add(new PointData(i, -1.25 + 2.0 * i + 0.75 * i * i));
            PolynomialModel model = LeastSquaresSolver.Fit(points, 2);
            AssertNear(model.Coefficients[0], -1.25, 1e-9, "a0");
            AssertNear(model.Coefficients[1], 2.0, 1e-9, "a1");
            AssertNear(model.Coefficients[2], 0.75, 1e-9, "a2");
            AssertNear(model.RootMeanSquaredError, 0.0, 1e-9, "RMSE");
        }

        private static void TestCsvImport()
        {
            List<PointData> points = DataImport.ReadDelimitedText("X;Y\n0;1,5\n1;2,5\n2;5,5\n");
            if (points.Count != 3)
                throw new Exception("Expected three points, got " + points.Count.ToString(CultureInfo.InvariantCulture));
            AssertNear(points[1].Y, 2.5, 1e-12, "CSV Y value");
        }

        private static void TestRankDetection()
        {
            List<PointData> points = new List<PointData>();
            points.Add(new PointData(1.0, 2.0));
            points.Add(new PointData(1.0, 3.0));
            points.Add(new PointData(1.0, 4.0));
            bool threw = false;
            try { LeastSquaresSolver.Fit(points, 2); }
            catch (InvalidOperationException) { threw = true; }
            if (!threw)
                throw new Exception("Expected singular-data exception.");
        }

        private static void AssertNear(double actual, double expected, double tolerance, string name)
        {
            if (Math.Abs(actual - expected) > tolerance)
                throw new Exception(name + ": expected " + expected.ToString("G17", CultureInfo.InvariantCulture) +
                    ", got " + actual.ToString("G17", CultureInfo.InvariantCulture));
        }
    }
}
