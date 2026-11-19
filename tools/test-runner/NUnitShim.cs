// Unity 外での確認用に、テストが使う NUnit の API だけを再現したもの(Unity では本物の NUnit を使う)
using System;
using System.Collections;
using System.Linq;

namespace NUnit.Framework
{
    [AttributeUsage(AttributeTargets.Method)] public class TestAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public class TestCaseAttribute : Attribute { public object[] Arguments; public TestCaseAttribute(params object[] args) { Arguments = args ?? new object[] { null }; } }
    [AttributeUsage(AttributeTargets.Parameter)]
    public class ValueSourceAttribute : Attribute { public string SourceName; public ValueSourceAttribute(string name) { SourceName = name; } }

    public class AssertionException : Exception { public AssertionException(string m) : base(m) { } }

    public class Constraint
    {
        readonly Func<object, bool> pred;
        public string Desc;
        public Constraint(Func<object, bool> p, string d) { pred = p; Desc = d; }
        public virtual bool Matches(object actual) => pred(actual);
        public OrBuilder Or => new OrBuilder(this);
    }

    public class OrBuilder
    {
        readonly Constraint left;
        public OrBuilder(Constraint l) { left = l; }
        public Constraint EqualTo(object e) { var r = Is.EqualTo(e); return new Constraint(a => left.Matches(a) || r.Matches(a), left.Desc + " or " + r.Desc); }
    }

    public class EqualConstraint : Constraint
    {
        readonly object expected;
        double tolerance;
        public EqualConstraint(object e) : base(null, "equal to " + e) { expected = e; }
        public EqualConstraint Within(double t) { tolerance = t; Desc += " ±" + t; return this; }
        public override bool Matches(object actual)
        {
            if (Num.Is(actual) && Num.Is(expected)) return Math.Abs(Num.D(actual) - Num.D(expected)) <= tolerance;
            return Equals(actual, expected);
        }
    }

    static class Num
    {
        public static bool Is(object o) => o is float || o is double || o is int || o is long;
        public static double D(object o) => Convert.ToDouble(o);
    }

    public class NotBuilder
    {
        public Constraint EqualTo(object e) { var c = Is.EqualTo(e); return new Constraint(a => !c.Matches(a), "not " + c.Desc); }
        public Constraint Null => new Constraint(a => a != null, "not null");
    }

    public static class Is
    {
        public static NotBuilder Not => new NotBuilder();
        public static EqualConstraint EqualTo(object e) => new EqualConstraint(e);
        public static Constraint Null => new Constraint(a => a == null, "null");
        public static Constraint True => new Constraint(a => a is bool b && b, "true");
        public static Constraint False => new Constraint(a => a is bool b && !b, "false");
        public static Constraint Empty => new Constraint(a => !((IEnumerable)a).Cast<object>().Any(), "empty");
        public static Constraint GreaterThan(object x) => new Constraint(a => Num.D(a) > Num.D(x), "> " + x);
        public static Constraint GreaterThanOrEqualTo(object x) => new Constraint(a => Num.D(a) >= Num.D(x), ">= " + x);
        public static Constraint LessThan(object x) => new Constraint(a => Num.D(a) < Num.D(x), "< " + x);
        public static Constraint LessThanOrEqualTo(object x) => new Constraint(a => Num.D(a) <= Num.D(x), "<= " + x);
        public static Constraint InRange(object lo, object hi) => new Constraint(a => Num.D(a) >= Num.D(lo) && Num.D(a) <= Num.D(hi), $"in [{lo}, {hi}]");
    }

    public static class Assert
    {
        public static void That(object actual, Constraint c, string message = null)
        {
            if (!c.Matches(actual)) throw new AssertionException($"Expected {c.Desc} but was {Show(actual)}. {message}");
        }
        public static void Fail(string message) => throw new AssertionException(message);
        static string Show(object o) => o is IEnumerable e && !(o is string) ? $"[{e.Cast<object>().Count()} items]" : o?.ToString() ?? "null";
    }

    public static class CollectionAssert
    {
        public static void AreEqual(IEnumerable a, IEnumerable b, string message = null)
        {
            if (!a.Cast<object>().SequenceEqual(b.Cast<object>())) throw new AssertionException("Collections differ. " + message);
        }
        public static void AreNotEqual(IEnumerable a, IEnumerable b, string message = null)
        {
            if (a.Cast<object>().SequenceEqual(b.Cast<object>())) throw new AssertionException("Collections are equal. " + message);
        }
    }
}
