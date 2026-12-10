using RWCustom;
using RainMeadow.Generics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using BepInEx.Bootstrap;
using UnityEngine;
using System.Collections;

namespace RainMeadow
{
    public abstract class OnlineState : Generics.IPrimaryDelta<OnlineState>
    {
        public StateHandler handler;
        public bool[] valueFlags;

        public bool IsDelta { get; set; }
        public bool IsEmptyDelta => IsDelta && !this.valueFlags.Any(x => x);

        protected OnlineState()
        {
            handler = handlersByType[GetType()];
            valueFlags = new bool[handler.ngroups];
        }

        // Warning: not a deep clone
        public OnlineState Clone()
        {
            var e = (OnlineState)MemberwiseClone();
            e.valueFlags = new bool[handler.ngroups];
            return e;
        }

        // todo figure out how to handle indexes for modded stuff (so doesn't depend on load-order and so forth)
        public class StateType : ExtEnum<StateType>
        {
            public StateType(string value, bool register = false) : base(value, register) { }
            public static readonly StateType Unknown = new("Unknown", true); // sending zeroes over should error out
        }

        public static OnlineState ParsePolymorph(Serializer serializer)
        {
            return handlersByEnum[new StateType(ExtEnumSync.GetExtEnumValue<StateType>(serializer.reader.ReadByte()))].factory();
        }

        public void WritePolymorph(Serializer serializer)
        {
            serializer.writer.Write(handler.StateTypeIndex);
        }

        private static Dictionary<StateType, StateHandler> handlersByEnum = new Dictionary<StateType, StateHandler>();
        private static Dictionary<Type, StateHandler> handlersByType = new Dictionary<Type, StateHandler>();

        internal static void InitializeBuiltinTypes(IEnumerable<Assembly> assemblies)
        {
            _ = StateType.Unknown; // runs static init
            foreach (Type type in assemblies.SelectMany(assembly => assembly.GetTypesSafely()))
            {
                if (type.IsAbstract || !typeof(OnlineState).IsAssignableFrom(type))
                    continue;
                try
                {
                    StateType stateType = new(type.FullName!, true);
                    handlersByEnum[stateType] = handlersByType[type] = new StateHandler(stateType, type);
                }
                catch (Exception)
                {
                    RainMeadow.Error(
                        type.Assembly == Assembly.GetExecutingAssembly() ?
                            $"Error registering OnlineState for builtin type: {type.FullName}" :
                            $"{type.Assembly.FullName}:{type.FullName}"
                    );
                    throw;
                }
            }
        }

        public virtual void CustomSerialize(Serializer serializer)
        {
            try
            {
                long wasPos = serializer.Position;
                Type? type = null; StateProfiler.StateForm form = StateProfiler.StateForm.Default;
                if (StateProfiler.Instance is not null && serializer.IsWriting)
                {
                    (type, form) = StateProfiler.Instance.GetForm(this);
                    StateProfiler.Instance.PushSize(type, form);
                }
                handler.serialize(this, serializer);
                if (StateProfiler.Instance is not null && serializer.IsWriting)
                {
                    StateProfiler.Instance?.PopSize(type!, serializer.Position - wasPos, form);
                }
                RainMeadow.Trace($"{this} (delta?:{IsDelta}) took {serializer.Position - wasPos}");
            }
            catch (Exception e)
            {
                RainMeadow.Error($"Error serializing {this.GetType()}");
                RainMeadow.Error(e);
                throw;
            }
        }

        public virtual OnlineState Delta(OnlineState baseline)
        {
            if (baseline == null) throw new ArgumentNullException();
            if (baseline.IsDelta) throw new InvalidProgrammerException("baseline is delta");
            if (IsDelta) throw new InvalidProgrammerException("self is delta");

            if (this.handler.deltaSupport == StateHandler.DeltaSupport.None || baseline.handler != this.handler)
            {
                return this.Clone();
            }

            try
            {
                var result = handler.delta(this, baseline);
                if (!result.IsDelta) throw new InvalidProgrammerException("did not produce a delta");
                return result;
            }
            catch (Exception e)
            {
                RainMeadow.Error($"Error Delta {this.GetType()}");
                RainMeadow.Error(e);
                throw;
            }
        }

        public virtual OnlineState ApplyDelta(OnlineState incoming)
        {
            if (incoming == null) throw new ArgumentNullException();

            if (incoming.IsDelta)
            {
                if (incoming.handler != this.handler) throw new InvalidProgrammerException("Incoming changed types but sent a delta");
            }
            else
            {
                return incoming.Clone();
            }

            if (!incoming.IsDelta) throw new InvalidProgrammerException("incoming not delta");
            if (IsDelta) throw new InvalidProgrammerException("self is delta");
            try
            {
                var result = handler.applydelta(this, incoming);
                if (result.IsDelta) throw new InvalidProgrammerException("produced a delta");
                return result;
            }
            catch (Exception e)
            {
                RainMeadow.Error($"Error ApplyDelta {this.GetType()}");
                RainMeadow.Error(e);
                throw;
            }
        }
        /// <summary>
        /// Denotes that this field will be sent to all peers subscribed to my resource.
        /// <para>For floating points including vectors use the better optimized <see cref="OnlineFieldHalf"/> unless you need high percission.</para>
        /// <para>For <see cref="Color"/> use <see cref="OnlineFieldColorRgbAttribute"/></para>
        /// </summary>
        public class OnlineFieldAttribute : Attribute
        {
            public string group; // things on the same group are gruped in deltas, saving bytes
            public bool nullable; // field can be null
            public bool polymorphic; // type of field needs to be serialized/parsed
            public bool longList; // field needs ushort for indexes rather than bytes
            public bool always; // field is always sent, to be used as key

            public OnlineFieldAttribute(string group = "default", bool nullable = false, bool polymorphic = false, bool always = false)
            {
                this.group = group;
                this.nullable = nullable;
                this.polymorphic = polymorphic;
                this.always = always;
            }

            public virtual Expression SerializerCallMethod(FieldInfo f, Expression serializerRef, Expression fieldRef)
            {
                var method = Serializer.GetSerializationMethod(f.FieldType, nullable, polymorphic, longList);
                if (method.DeclaringType is null)
                {
                    return Expression.Call(method, serializerRef, fieldRef);
                }
                else
                {
                    return Expression.Call(serializerRef, method, fieldRef);
                }
            }

            public virtual Expression ComparisonMethod(FieldInfo f, MemberExpression currentField, MemberExpression baselineField)
            {
                Expression comparisonExpression = Expression.Equal(currentField, baselineField);

                if (typeof(Serializer).GetMethod(nameof(Serializer.EqualSerialization), [f.FieldType, f.FieldType]) is MethodInfo comparisonMethod)
                {
                    comparisonExpression = Expression.Call(
                        comparisonMethod,
                        Expression.Convert(currentField, f.FieldType),
                        Expression.Convert(baselineField, f.FieldType)
                    );
                }
                else
                {
                    Type? enumerableType = null;
                    if (f.FieldType.IsArray) 
                        enumerableType = f.FieldType.GetElementType();
                    else if (!typeof(IComparable).IsAssignableFrom(f.FieldType) // stops strings and others stuff to fall in
                        && f.FieldType.IsEnumerable(out var enumerableInterface))
                    {
                        enumerableType = enumerableInterface.GetGenericArguments()[0];
                    }
            
                    if (enumerableType is not null)
                    {
                        comparisonExpression = Expression.Call(
                            typeof(Enumerable).GetMethods().First(m => m.Name == nameof(Enumerable.SequenceEqual) && m.IsGenericMethodDefinition && m.GetParameters().Length == 2).MakeGenericMethod(enumerableType),
                            Expression.Convert(currentField, typeof(IEnumerable<>).MakeGenericType(enumerableType)),
                            Expression.Convert(baselineField, typeof(IEnumerable<>).MakeGenericType(enumerableType))
                        );
                    }
                }

                return Expression.Condition(
                    comparisonExpression,
                    Expression.Constant(true),
                    Expression.Block(Expression.Call(
                        Expression.Field(null, typeof(OnlineManager).GetField(nameof(OnlineManager.recentFailedComparisons))),
                        typeof(OnlineManager).GetField(nameof(OnlineManager.recentFailedComparisons)).FieldType.GetMethod("Add"),
                        Expression.Constant(f)
                    ), Expression.Constant(false))
                );
            }
        }

        /// <summary>
        /// Optimizes sending floating point values by halving their percission which saves bandwidth.
        /// </summary>
        public class OnlineFieldHalf : OnlineFieldAttribute
        {
            public OnlineFieldHalf(string group = "default", bool nullable = false, bool polymorphic = false, bool always = false) : base(group, nullable, polymorphic, always) { }
            public override Expression SerializerCallMethod(FieldInfo f, Expression serializerRef, Expression fieldRef)
            {
                return Expression.Call(serializerRef, typeof(Serializer).GetMethods().First(m =>
                nullable ? m.Name == nameof(Serializer.SerializeHalfNullable)
                : m.Name == nameof(Serializer.SerializeHalf) && m.GetParameters()[0].ParameterType == f.FieldType.MakeByRefType()), fieldRef);
            }
            public override Expression ComparisonMethod(FieldInfo f, MemberExpression currentField, MemberExpression baselineField)
            {
                Expression? halfComparisonExpression = null;
                Type halfType = f.FieldType;
                
                // Compare field cut in half instead of the full one
                if (typeof(Extensions).GetMethod(nameof(Extensions.EqualHalf), [halfType, halfType]) is MethodInfo haftComparisonMethod)
                {
                    halfComparisonExpression = Expression.Call(
                        haftComparisonMethod,
                        Expression.Convert(currentField, halfType),
                        Expression.Convert(baselineField, halfType)
                    );
                }

                if (halfComparisonExpression is not null)
                {
                    return Expression.Condition(
                        halfComparisonExpression,
                        Expression.Constant(true),
                        Expression.Block(Expression.Call(
                            Expression.Field(null, typeof(OnlineManager).GetField(nameof(OnlineManager.recentFailedComparisons))),
                            typeof(OnlineManager).GetField(nameof(OnlineManager.recentFailedComparisons)).FieldType.GetMethod("Add"),
                            Expression.Constant(f)
                        ), Expression.Constant(false))
                    );
                }
                return base.ComparisonMethod(f, currentField, baselineField);
            }
        }

        /// <summary>
        /// Optimizes sending <see cref="Color"/> data.
        /// </summary>
        public class OnlineFieldColorRgbAttribute : OnlineFieldAttribute
        {
            public OnlineFieldColorRgbAttribute(string group = "default", bool nullable = false, bool polymorphic = false, bool always = false) : base(group, nullable, polymorphic, always) { }
            public override Expression SerializerCallMethod(FieldInfo f, Expression serializerRef, Expression fieldRef)
            {
                return Expression.Call(serializerRef, typeof(Serializer).GetMethods().First(m =>
                nullable ? m.Name == nameof(Serializer.SerializeRGBNullable)
                : m.Name == nameof(Serializer.SerializeRGB) && m.GetParameters()[0].ParameterType == f.FieldType.MakeByRefType()), fieldRef);
            }
        }

        public enum PrecisionLevel
        {
            SingleByte,
            DoubleByte,
            Full
        }
        /// <summary>
        /// Optimizes sending bounded <see cref="float"/> data by cutting it evenly, with configurable precision.
        /// </summary>
        public class OnlineFieldBoundedFloat : OnlineFieldAttribute
        {
            public PrecisionLevel precisionLevel;
            public float min;
            public float max;
            public OnlineFieldBoundedFloat(float min, float max, PrecisionLevel precision = PrecisionLevel.SingleByte, string group = "default", bool nullable = false, bool polymorphic = false, bool always = false)
                 : base(group, nullable, polymorphic, always)
            {
                this.min = min;
                this.max = max;
                this.precisionLevel = precision;
            }
            public override Expression ComparisonMethod(FieldInfo f, MemberExpression currentField, MemberExpression baselineField)
            {
                Expression? evenCutComparisonExpression = null;
                Type numType = f.FieldType;
                
                // Compare field when it's cut instead of the full one
                if (precisionLevel == PrecisionLevel.Full)
                {
                    if (typeof(Utils).GetMethod(nameof(Utils.EqualEvenlyCut32Bits), [numType, numType, numType, numType]) is MethodInfo cutComparisonMethod)
                    {
                        evenCutComparisonExpression = Expression.Call(
                            cutComparisonMethod,
                            Expression.Convert(currentField, numType),
                            Expression.Convert(baselineField, numType),
                            Expression.Constant(min),
                            Expression.Constant(max)
                        );
                    }
                }
                else if (precisionLevel == PrecisionLevel.DoubleByte)
                {
                    if (typeof(Utils).GetMethod(nameof(Utils.EqualEvenlyCut16Bits), [numType, numType, numType, numType]) is MethodInfo cutComparisonMethod)
                    {
                        evenCutComparisonExpression = Expression.Call(
                            cutComparisonMethod,
                            Expression.Convert(currentField, numType),
                            Expression.Convert(baselineField, numType),
                            Expression.Constant(min),
                            Expression.Constant(max)
                        );
                    }
                }
                else if (precisionLevel == PrecisionLevel.SingleByte)
                {
                    if (typeof(Utils).GetMethod(nameof(Utils.EqualEventlyCut8Bits), [numType, numType, numType, numType]) is MethodInfo cutComparisonMethod)
                    {
                        evenCutComparisonExpression = Expression.Call(
                            cutComparisonMethod,
                            Expression.Convert(currentField, numType),
                            Expression.Convert(baselineField, numType),
                            Expression.Constant(min),
                            Expression.Constant(max)
                        );
                    }
                }
                
                if (evenCutComparisonExpression is not null)
                {
                    return Expression.Condition(
                        evenCutComparisonExpression,
                        Expression.Constant(true),
                        Expression.Block(Expression.Call(
                            Expression.Field(null, typeof(OnlineManager).GetField(nameof(OnlineManager.recentFailedComparisons))),
                            typeof(OnlineManager).GetField(nameof(OnlineManager.recentFailedComparisons)).FieldType.GetMethod("Add"),
                            Expression.Constant(f)
                        ), Expression.Constant(false))
                    );
                }
                return base.ComparisonMethod(f, currentField, baselineField);
            }
            public override Expression SerializerCallMethod(FieldInfo f, Expression serializerRef, Expression fieldRef)
            {
                if (precisionLevel == PrecisionLevel.Full)
                    return Expression.Call(serializerRef, typeof(Serializer).GetMethods().First(m =>
                        (nullable 
                            ? m.Name == nameof(Serializer.SerializeEvenlyCut32BitsNullable)
                            : m.Name == nameof(Serializer.SerializeEvenlyCut32Bits)) 
                        && m.GetParameters()[0].ParameterType == f.FieldType.MakeByRefType() && m.GetParameters().Length == 3),
                        fieldRef, Expression.Constant(min), Expression.Constant(max));
                else if (precisionLevel == PrecisionLevel.DoubleByte)
                    return Expression.Call(serializerRef, typeof(Serializer).GetMethods().First(m =>
                        (nullable 
                            ? m.Name == nameof(Serializer.SerializeEvenlyCut16BitsNullable)
                            : m.Name == nameof(Serializer.SerializeEvenlyCut16Bits)) 
                        && m.GetParameters()[0].ParameterType == f.FieldType.MakeByRefType() && m.GetParameters().Length == 3),
                        fieldRef, Expression.Constant(min), Expression.Constant(max));
                else if (precisionLevel == PrecisionLevel.SingleByte)
                    return Expression.Call(serializerRef, typeof(Serializer).GetMethods().First(m =>
                        (nullable 
                            ? m.Name == nameof(Serializer.SerializeEvenlyCut8BitsNullable)
                            : m.Name == nameof(Serializer.SerializeEvenlyCut8Bits)) 
                        && m.GetParameters()[0].ParameterType == f.FieldType.MakeByRefType() && m.GetParameters().Length == 3),
                        fieldRef, Expression.Constant(min), Expression.Constant(max));
                
                return base.SerializerCallMethod(f, serializerRef, fieldRef);
            }
        }

        
        /// <summary>
        /// Optimizes sending unit <see cref="Vector2"/> data by sending their angle instead of their 2 values.
        /// </summary>
        public class OnlineFieldUnitVector : OnlineFieldAttribute
        {
            public PrecisionLevel precisionLevel;
            public OnlineFieldUnitVector(PrecisionLevel precision = PrecisionLevel.DoubleByte, string group = "default", bool nullable = false, bool polymorphic = false, bool always = false)
                 : base(group, nullable, polymorphic, always)
            {
                this.precisionLevel = precision;
            }
            public override Expression ComparisonMethod(FieldInfo f, MemberExpression currentField, MemberExpression baselineField)
            {
                Expression? evenCutComparisonExpression = null;
                Type vectorType = f.FieldType;
                
                // Compare field when it's cut instead of the full one
                if (precisionLevel == PrecisionLevel.Full)
                {
                    if (typeof(Utils).GetMethod(nameof(Utils.EqualEvenlyCut32Bits), [vectorType, vectorType]) is MethodInfo cutComparisonMethod)
                    {
                        evenCutComparisonExpression = Expression.Call(
                            cutComparisonMethod,
                            Expression.Convert(currentField, vectorType),
                            Expression.Convert(baselineField, vectorType)
                        );
                    }
                }
                else if (precisionLevel == PrecisionLevel.DoubleByte)
                {
                    if (typeof(Utils).GetMethod(nameof(Utils.EqualEvenlyCut16Bits), [vectorType, vectorType]) is MethodInfo cutComparisonMethod)
                    {
                        evenCutComparisonExpression = Expression.Call(
                            cutComparisonMethod,
                            Expression.Convert(currentField, vectorType),
                            Expression.Convert(baselineField, vectorType)
                        );
                    }
                }
                else if (precisionLevel == PrecisionLevel.SingleByte)
                {
                    if (typeof(Utils).GetMethod(nameof(Utils.EqualEventlyCut8Bits), [vectorType, vectorType]) is MethodInfo cutComparisonMethod)
                    {
                        evenCutComparisonExpression = Expression.Call(
                            cutComparisonMethod,
                            Expression.Convert(currentField, vectorType),
                            Expression.Convert(baselineField, vectorType)
                        );
                    }
                }
                
                if (evenCutComparisonExpression is not null)
                {
                    return Expression.Condition(
                        evenCutComparisonExpression,
                        Expression.Constant(true),
                        Expression.Block(Expression.Call(
                            Expression.Field(null, typeof(OnlineManager).GetField(nameof(OnlineManager.recentFailedComparisons))),
                            typeof(OnlineManager).GetField(nameof(OnlineManager.recentFailedComparisons)).FieldType.GetMethod("Add"),
                            Expression.Constant(f)
                        ), Expression.Constant(false))
                    );
                }
                return base.ComparisonMethod(f, currentField, baselineField);
            }
            public override Expression SerializerCallMethod(FieldInfo f, Expression serializerRef, Expression fieldRef)
            {
                if (precisionLevel == PrecisionLevel.Full)
                    return Expression.Call(serializerRef, typeof(Serializer).GetMethods().First(m =>
                        (nullable 
                            ? m.Name == nameof(Serializer.SerializeEvenlyCut32BitsNullable)
                            : m.Name == nameof(Serializer.SerializeEvenlyCut32Bits)) 
                        && m.GetParameters()[0].ParameterType == f.FieldType.MakeByRefType() && m.GetParameters().Length == 1),
                        fieldRef);
                else if (precisionLevel == PrecisionLevel.DoubleByte)
                    return Expression.Call(serializerRef, typeof(Serializer).GetMethods().First(m =>
                        (nullable 
                            ? m.Name == nameof(Serializer.SerializeEvenlyCut16BitsNullable)
                            : m.Name == nameof(Serializer.SerializeEvenlyCut16Bits)) 
                        && m.GetParameters()[0].ParameterType == f.FieldType.MakeByRefType() && m.GetParameters().Length == 1),
                        fieldRef);
                else if (precisionLevel == PrecisionLevel.SingleByte)
                    return Expression.Call(serializerRef, typeof(Serializer).GetMethods().First(m =>
                        (nullable 
                            ? m.Name == nameof(Serializer.SerializeEvenlyCut8BitsNullable)
                            : m.Name == nameof(Serializer.SerializeEvenlyCut8Bits)) 
                        && m.GetParameters()[0].ParameterType == f.FieldType.MakeByRefType() && m.GetParameters().Length == 1),
                        fieldRef);
                
                return base.SerializerCallMethod(f, serializerRef, fieldRef);
            }
        }

        /// <summary>
        /// Optimizes sending small <see cref="Vector2"/> data that doesn't move too much around a certain norm.
        /// The Vector is estimated with 2 <see cref="byte"/> and a <see cref="bool"/>.
        /// The normOffset is the target lenght the vector rests. It is substracted from the vector norm on calculation.
        /// Norm can go up to ~14.8 around offset. The angle is an even 8bits split. Inverted determine if the vector is above its usual norm or not.
        /// </summary>
        public class OnlineFieldByteVector : OnlineFieldAttribute
        {
            public float normOffset;
            public OnlineFieldByteVector(float normOffset = 0, string group = "default", bool nullable = false, bool polymorphic = false, bool always = false)
                 : base(group, nullable, polymorphic, always)
            {
                this.normOffset = normOffset;
            }
            public override Expression ComparisonMethod(FieldInfo f, MemberExpression currentField, MemberExpression baselineField)
            {
                Expression? comparisonExpression = null;
                Type vectorType = f.FieldType;
                
                // Compare field when it's cut instead of the full one
                if (typeof(Utils).GetMethod(nameof(Utils.EqualByteVector), [vectorType, vectorType, typeof(float)]) is MethodInfo byteComparisonMethod)
                {
                    comparisonExpression = Expression.Call(
                        byteComparisonMethod,
                        Expression.Convert(currentField, vectorType),
                        Expression.Convert(baselineField, vectorType),
                        Expression.Constant(normOffset)
                    );
                }
                
                if (comparisonExpression is not null)
                {
                    return Expression.Condition(
                        comparisonExpression,
                        Expression.Constant(true),
                        Expression.Block(Expression.Call(
                            Expression.Field(null, typeof(OnlineManager).GetField(nameof(OnlineManager.recentFailedComparisons))),
                            typeof(OnlineManager).GetField(nameof(OnlineManager.recentFailedComparisons)).FieldType.GetMethod("Add"),
                            Expression.Constant(f)
                        ), Expression.Constant(false))
                    );
                }
                return base.ComparisonMethod(f, currentField, baselineField);
            }
            public override Expression SerializerCallMethod(FieldInfo f, Expression serializerRef, Expression fieldRef)
            {
                return Expression.Call(serializerRef, typeof(Serializer).GetMethods().First(m =>
                    (nullable 
                        ? m.Name == nameof(Serializer.SerializeByteVectorNullable)
                        : m.Name == nameof(Serializer.SerializeByteVector)) 
                    && m.GetParameters()[0].ParameterType == f.FieldType.MakeByRefType()),
                    fieldRef, Expression.Constant(normOffset));
            }
        }
        /// <summary>
        /// Denotes that certain inherrited OnlineFields should be ignored.
        /// </summary>
        public class OmitFieldsAttribute : Attribute
        {
            public string[] fields;

            public OmitFieldsAttribute(params string[] v)
            {
                this.fields = v;
            }
        }

        public class DeltaSupportAttribute : Attribute { public StateHandler.DeltaSupport level; }

        public class StateHandler
        {
            public OnlineState.StateType stateType;
            public Type type;
            public DeltaSupport deltaSupport;
            public Func<OnlineState> factory;
            public Action<OnlineState, Serializer> serialize;
            public Func<OnlineState, OnlineState, OnlineState> delta;
            public Func<OnlineState, OnlineState, OnlineState> applydelta;
            public int ngroups;
            private byte _stateTypeIndex;
            private int _stateTypeIndexVersion;
            public byte StateTypeIndex
            {
                get
                {
                    if (ExtEnumSync.OnlineStateTypeMap.version != _stateTypeIndexVersion)
                    {
                        _stateTypeIndexVersion = ExtEnumSync.OnlineStateTypeMap.version;
                        _stateTypeIndex = this.stateType.MappedIndex();
                    }
                    return _stateTypeIndex;
                }
            }

            /// <summary>
            /// DeltaSupport allows for only sending out variables when they've updated. This can help reduce bandwidth usage
            /// but will add CPU overhead.
            /// </summary>
            public enum DeltaSupport
            {
                /// <summary> Sync everything as-is everytime. No delta overhead. Most efficient for small independent fields. </summary>
                None,
                /// <summary> Copy the Delta Support level of my parent class. </summary>
                FollowsContainer,
                /// <summary> Send in full on change. If null, send boolean null bit. </summary>
                NullableDelta,
                /// <summary> Use with Root Delta States </summary>
                Full
            }

            // Welcome to Expression Trees hell
            public StateHandler(OnlineState.StateType stateType, Type type)
            {
                RainMeadow.Debug($"Registering " + type.FullName);
                try
                {
                    if (!type.IsValueType && !type.IsClass) throw new InvalidProgrammerException("not class or struct");
                    this.stateType = stateType;
                    this._stateTypeIndexVersion = ExtEnumSync.OnlineStateTypeMap.version;
                    this._stateTypeIndex = stateType.MappedIndex();
                    this.type = type;
                    this.deltaSupport = type.GetCustomAttribute<DeltaSupportAttribute>()?.level ?? DeltaSupport.None;

                    if (deltaSupport == DeltaSupport.None) RainMeadow.Debug("No delta support for type: " + type.Name);

                    BindingFlags anyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

                    var tresults = new List<FieldInfo>();
                    var t = type; while (t != null) { tresults.AddRange(t.GetFields(anyInstance | BindingFlags.DeclaredOnly).Where(f => f.GetCustomAttribute<OnlineFieldAttribute>() != null)); t = t.BaseType; }
                    if (type.GetCustomAttribute<OmitFieldsAttribute>() is OmitFieldsAttribute omitFields)
                    {
                        RainMeadow.Debug("omitting fields: " + string.Join(" ", omitFields.fields));
                        tresults = tresults.Where(f => !omitFields.fields.Contains(f.Name)).ToList();
                    }
                    var fields = tresults.ToArray();
                    RainMeadow.Debug($"found {fields.Length} fields");
                    if (fields.Length > 0) RainMeadow.Debug(fields.Select(f => $"{f.FieldType.Name} {f.Name}").Aggregate((a, b) => a + "\n" + b));
                    else throw new InvalidProgrammerException($"Type {type} has no online fields");
                    var keys = fields.Where(o => o.GetCustomAttribute<OnlineFieldAttribute>().always).ToList();
                    Dictionary<string, List<FieldInfo>> deltaGroups = fields.Where(o => !o.GetCustomAttribute<OnlineFieldAttribute>().always).GroupBy(o => o.GetCustomAttribute<OnlineFieldAttribute>().group).ToDictionary(g => g.Key, g => g.ToList());
                    ngroups = deltaGroups.Count;
                    RainMeadow.Debug($"found {ngroups} groups");

                    var valueFlagsAcessor = typeof(OnlineState).GetField(nameof(OnlineState.valueFlags), anyInstance);
                    var isDeltaProperty = typeof(OnlineState).GetProperty(nameof(OnlineState.IsDelta), anyInstance);
                    var baselineAcessor = typeof(RootDeltaState).GetField(nameof(RootDeltaState.baseline), anyInstance);
                    var tickAcessor = typeof(RootDeltaState).GetField(nameof(RootDeltaState.tick), anyInstance);
                    var serializerIsDeltaAcessor = typeof(Serializer).GetField(nameof(Serializer.IsDelta), anyInstance);
                    var serializeBoolRef = typeof(Serializer).GetMethod(nameof(Serializer.Serialize), [typeof(bool).MakeByRefType()]);
                    var serializeBoolTableRef = typeof(Serializer).GetMethod(nameof(Serializer.Serialize), [typeof(bool[]).MakeByRefType()]);
                    var serializeUintRef = typeof(Serializer).GetMethod(nameof(Serializer.Serialize), [typeof(uint).MakeByRefType()]);

                    var expressions = new List<Expression>();

                    // make factory

                    factory = Expression.Lambda<Func<OnlineState>>(Expression.New(type.GetConstructor(new Type[] { }))).Compile();

                    // make serialize func

                    ParameterExpression self = Expression.Parameter(typeof(OnlineState), "self");
                    ParameterExpression selfConverted = Expression.Variable(type, "selfConverted");
                    ParameterExpression serializer = Expression.Parameter(typeof(Serializer), "serializer");

                    MemberExpression serializerIsDelta = Expression.Field(serializer, serializerIsDeltaAcessor);
                    MemberExpression selfIsDelta = Expression.Property(self, isDeltaProperty);

                    expressions = new List<Expression>();
                    expressions.Add(Expression.Assign(selfConverted, Expression.Convert(self, type)));

                    switch (deltaSupport)
                    {
                        case DeltaSupport.None:
                            // serializer.Serialize(ref field);
                            expressions.Add(Expression.Block(fields.Select(
                                f => f.GetCustomAttribute<OnlineFieldAttribute>().SerializerCallMethod(f, serializer, Expression.Field(selfConverted, f))
                            ).Where(e => e != null)));
                            break;
                        case DeltaSupport.FollowsContainer:
                            // Main delta-aware serialization logic here

                            //      state.IsDelta = serializer.IsDelta;
                            //      serializer.Serialize(ref fieldsToAlwaysSend);

                            //      if (serializer.IsDelta) serializer.Serialize(ref hasGroupValue);

                            // then, for each group
                            //      if (!serializer.IsDelta || hasGroupValue[n])
                            //      {
                            //          serializer.Serialize(ref fieldInGroup);
                            //      }

                            expressions.Add(Expression.Assign(selfIsDelta, serializerIsDelta));

                            // always send
                            if (keys.Count > 0)
                            {
                                expressions.Add(Expression.Block(keys.Select(
                                        f => f.GetCustomAttribute<OnlineFieldAttribute>().SerializerCallMethod(f, serializer, Expression.Field(selfConverted, f))
                                    ).Where(e => e != null)));
                            }

                            // serialize value flags if delta
                            expressions.Add(Expression.IfThen(serializerIsDelta,
                                Expression.Call(serializer, serializeBoolTableRef, Expression.Field(selfConverted, valueFlagsAcessor))
                            ));

                            // serialize each group
                            for (int i = 0; i < ngroups; i++)
                            {
                                if (deltaGroups[deltaGroups.Keys.ToList()[i]].Count == 0) continue;

                                // expressions.Add(Expression.IfThen(serializerIsDelta,
                                //     Expression.Call(serializer, serializeBoolRef, [
                                //         Expression.ArrayAccess(Expression.Field(selfConverted, valueFlagsAcessor), Expression.Constant(i))
                                //     ]))
                                // );

                                var deltagroupname = deltaGroups.Keys.ToList()[i];
                                expressions.Add(Expression.IfThen(
                                    Expression.OrElse(
                                        Expression.Not(serializerIsDelta),
                                        Expression.ArrayAccess(Expression.Field(selfConverted, valueFlagsAcessor), Expression.Constant(i))
                                    ),
#if TRACING
                                    Expression.Block(Expression.Invoke(Expression.Constant((Serializer s) => { if (s.IsWriting) RainMeadow.Trace("sending " + deltagroupname); }), serializer),
#endif
                                        Expression.Block(deltaGroups[deltaGroups.Keys.ToList()[i]].Select(
                                            f =>
#if TRACING
                                                Expression.Block(Expression.Invoke(Expression.Constant((Serializer s) => { if (s.IsWriting) RainMeadow.Trace(f.Name); }), serializer),
#endif
                                                f.GetCustomAttribute<OnlineFieldAttribute>().SerializerCallMethod(f, serializer, Expression.Field(selfConverted, f))
#if TRACING
                                            )
#endif
                                        ).Where(e => e != null))
#if TRACING
                                    )
#endif
                                ));
                            }
                            break;
                        case DeltaSupport.NullableDelta:
                            // if (serializer.IsDelta) // In a non-delta context, can only be non-delta
                            // {
                            //     serializer.Serialize(ref IsDelta);
                            //     serializer.IsDelta = IsDelta;
                            // }
                            // if (IsDelta) serializer.Serialize(ref hasGroupValue);
                            // if (!IsDelta || hasGroupValue)
                            // {
                            //     serializer.Serialize(ref fieldInGroup);
                            // }
                            expressions.Add(Expression.IfThen(serializerIsDelta, Expression.Block(
                                Expression.Call(serializer, serializeBoolRef, new[] { selfIsDelta }),
                                Expression.Assign(serializerIsDelta, selfIsDelta)
                            )));
                            goto case DeltaSupport.FollowsContainer;
                        case DeltaSupport.Full:
                            // serializer.Serialize(ref IsDelta);
                            // if (!serializer.IsDelta && IsDelta) { serializer.Serialize(ref Baseline); }
                            // serializer.IsDelta = IsDelta; // Serializer wraps this call and restores the previous value later
                            // ...etc
                            expressions.Add(Expression.Call(serializer, serializeBoolRef, new[] { selfIsDelta }));
                            expressions.Add(Expression.IfThen(Expression.AndAlso(Expression.Not(serializerIsDelta),
                                                                     selfIsDelta),
                                        Expression.Call(serializer, serializeUintRef, new[] { Expression.Field(selfConverted, baselineAcessor) })));
                            expressions.Add(Expression.Assign(serializerIsDelta, selfIsDelta));
                            goto case DeltaSupport.FollowsContainer;
                    }

                    serialize = Expression.Lambda<Action<OnlineState, Serializer>>(Expression.Block(new[] { selfConverted }, expressions), self, serializer).Compile();

                    // if supports delta
                    if (deltaSupport != DeltaSupport.None)
                    {
                        // make delta func

                        ParameterExpression baseline = Expression.Parameter(typeof(OnlineState), "baseline");
                        ParameterExpression baselineConverted = Expression.Variable(type, "baselineConverted");
                        ParameterExpression output = Expression.Variable(type, "output");
                        MethodInfo cloneRef = typeof(OnlineState).GetMethod("Clone", anyInstance);

                        // if (baseline == null) throw new InvalidProgrammerException("baseline is null");
                        // **if (baseline.IsDelta) throw new InvalidProgrammerException("baseline is delta");
                        // var output = DeepCopy();
                        // **output.IsDelta = true;
                        // **output.baseline = baseline.tick;
                        //
                        // output.fieldWithDelta = this.fieldWithDelta?.Delta(baseline.fieldWithDelta);
                        //
                        // output.hasGroupValue = field != baseline.field || field2 != baseline.field2;

                        expressions = new List<Expression>();
                        // todo arg checking
                        expressions.Add(Expression.Assign(selfConverted, Expression.Convert(self, type)));
                        expressions.Add(Expression.Assign(baselineConverted, Expression.Convert(baseline, type)));
                        expressions.Add(Expression.Assign(output, Expression.Convert(Expression.Call(selfConverted, cloneRef), type)));

                        expressions.Add(Expression.Assign(Expression.Property(output, isDeltaProperty), Expression.Constant(true)));
                        if (deltaSupport == DeltaSupport.Full)
                            expressions.Add(Expression.Assign(Expression.Field(output, baselineAcessor), Expression.Field(baselineConverted, tickAcessor)));

                        foreach (var f in fields)
                        {
                            // fields have already been copied, this is for sub-deltas

                            if (f.FieldType.GetInterfaces().Any(x => x.IsGenericType && (x.GetGenericTypeDefinition() == typeof(Generics.IDelta<>) || x.GetGenericTypeDefinition() == typeof(Generics.IPrimaryDelta<>))))
                            {
                                // IPrimaryDelta:   o.f = this.f ? (b.f ? this.f.delta(b.f) : this.f) : null // can this be simplified?
                                //                        b.f != null ? f?.delta(b.f) : f;
                                // IDelta:          o.f = this.f?.delta(b.f)
                                expressions.Add(Expression.Assign(Expression.Field(output, f),
                                            Expression.Condition(Expression.Equal(Expression.Field(selfConverted, f), Expression.Constant(null, f.FieldType)),
                                                Expression.Constant(null, f.FieldType),
                                                (f.FieldType.GetInterfaces().Any(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(Generics.IPrimaryDelta<>))) ?
                                                    Expression.Condition(Expression.Equal(Expression.Field(baselineConverted, f), Expression.Constant(null, f.FieldType)),
                                                    Expression.Field(selfConverted, f),
                                                    Expression.Convert(Expression.Call(Expression.Field(selfConverted, f), f.FieldType.GetMethod("Delta"), Expression.Field(baselineConverted, f)), f.FieldType))
                                                : Expression.Convert(Expression.Call(Expression.Field(selfConverted, f), f.FieldType.GetMethod("Delta"), Expression.Field(baselineConverted, f)), f.FieldType)
                                                )
                                           ));
                            }
                        }

                        // set flags for sent/omitted fields
                        for (int i = 0; i < ngroups; i++)
                        {
                            if (deltaGroups[deltaGroups.Keys.ToList()[i]].Count == 0) continue;
                            // valueFlags[i] = self.f != baseline.f || self.f2 != baseline.f2 || ...
                            expressions.Add(Expression.Assign(Expression.ArrayAccess(Expression.Field(output, valueFlagsAcessor), Expression.Constant(i)),
                                OrAny(deltaGroups[deltaGroups.Keys.ToList()[i]].Select(
                                        f => Expression.Not(
                                            (f.FieldType.GetInterfaces().Any(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IPrimaryDelta<>))) ?
                                                // (this.f && b.f) ? delta.f.isempty : (this.f == b.f)
                                                Expression.Condition(Expression.AndAlso(
                                                    Expression.NotEqual(Expression.Field(selfConverted, f), Expression.Constant(null, f.FieldType)),
                                                    Expression.NotEqual(Expression.Field(baselineConverted, f), Expression.Constant(null, f.FieldType))
                                                    ),
                                                    Expression.Call(Expression.Field(output, f), f.FieldType.GetProperty("IsEmptyDelta").GetMethod),
                                                    Expression.Equal(Expression.Field(selfConverted, f), Expression.Field(baselineConverted, f))
                                                )
                                            : (f.FieldType.GetInterfaces().Any(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IDelta<>))) ?
                                                Expression.Equal(Expression.Field(output, f), Expression.Constant(null, f.FieldType))
                                            : f.GetCustomAttribute<OnlineFieldAttribute>().ComparisonMethod(f, Expression.Field(selfConverted, f), Expression.Field(baselineConverted, f))
                                            )
                                    ).Where(e => e != null).ToArray())
                                ));
#if TRACING
                            expressions.Add(Expression.Block(
                                deltaGroups[deltaGroups.Keys.ToList()[i]].Select(
                                        f => Expression.Invoke(Expression.Constant((string n, bool v) =>
                                        {
                                            RainMeadow.Trace(n + " has changed?: " + v);
                                        }), Expression.Constant(f.Name), Expression.Not(
                                            (f.FieldType.GetInterfaces().Any(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IPrimaryDelta<>))) ?
                                                // (this.f && b.f) ? delta.f.isempty : (this.f == b.f)
                                                Expression.Condition(Expression.AndAlso(
                                                    Expression.NotEqual(Expression.Field(selfConverted, f), Expression.Constant(null, f.FieldType)),
                                                    Expression.NotEqual(Expression.Field(baselineConverted, f), Expression.Constant(null, f.FieldType))
                                                    ),
                                                    Expression.Call(Expression.Field(output, f), f.FieldType.GetProperty("IsEmptyDelta").GetMethod),
                                                    Expression.Equal(Expression.Field(selfConverted, f), Expression.Field(baselineConverted, f))
                                                )
                                            : (f.FieldType.GetInterfaces().Any(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IDelta<>))) ?
                                                Expression.Equal(Expression.Field(output, f), Expression.Constant(null, f.FieldType))
                                            : f.GetCustomAttribute<OnlineFieldAttribute>().ComparisonMethod(f, Expression.Field(selfConverted, f), Expression.Field(baselineConverted, f))
                                            )
                                    )
                                )));
                            var deltagroupname = deltaGroups.Keys.ToList()[i];
                            expressions.Add(Expression.Invoke(Expression.Constant((bool v) =>
                            {
                                RainMeadow.Trace(deltagroupname + " has value?: " + v);
                            }), Expression.ArrayAccess(Expression.Field(output, valueFlagsAcessor), Expression.Constant(i))));
#endif
                        }

                        expressions.Add(output); // return

                        delta = Expression.Lambda<Func<OnlineState, OnlineState, OnlineState>>(Expression.Block(new[] { selfConverted, baselineConverted, output }, expressions), self, baseline).Compile();

                        // make applydelta func

                        ParameterExpression incoming = Expression.Parameter(typeof(OnlineState));
                        ParameterExpression incomingConverted = Expression.Variable(type);
                        // self is baseline
                        // if (incoming == null) throw new InvalidProgrammerException("incoming is null");
                        // **if (!incoming.IsDelta) throw new InvalidProgrammerException("incoming not delta");
                        // var result = DeepClone();
                        // **result.tick = incoming.tick;
                        // if incoming.hasGroupValue
                        //      result.field1 = incoming.field1;
                        // return result;

                        expressions = new List<Expression>();
                        // todo arg checking
                        expressions.Add(Expression.Assign(selfConverted, Expression.Convert(self, type)));
                        expressions.Add(Expression.Assign(incomingConverted, Expression.Convert(incoming, type)));
                        expressions.Add(Expression.Assign(output, Expression.Convert(Expression.Call(selfConverted, cloneRef), type)));

                        if (deltaSupport != DeltaSupport.FollowsContainer && deltaSupport != DeltaSupport.NullableDelta)
                        {
                            expressions.Add(Expression.Assign(Expression.Field(output, tickAcessor), Expression.Field(incomingConverted, tickAcessor)));
                        }

                        for (int i = 0; i < ngroups; i++)
                        {
                            if (deltaGroups[deltaGroups.Keys.ToList()[i]].Count == 0) continue;

                            expressions.Add(Expression.IfThen(Expression.ArrayAccess(Expression.Field(incomingConverted, valueFlagsAcessor), Expression.Constant(i)),
                                    Expression.Block(deltaGroups[deltaGroups.Keys.ToList()[i]].Select(

                                        // regular:         o.f = i.f;
                                        // IPrimaryDelta:   o.f = f ? (i.f ? f.applydelta(i.f) : null) : i.f
                                        // IDelta:          o.f = f ? f.applydelta(i.f) : i.f

                                        f => Expression.Assign(Expression.Field(output, f),
                                            (f.FieldType.GetInterfaces().Any(x => x.IsGenericType && (x.GetGenericTypeDefinition() == typeof(Generics.IDelta<>) || x.GetGenericTypeDefinition() == typeof(Generics.IPrimaryDelta<>)))) ?
                                            Expression.Condition(Expression.Equal(Expression.Field(selfConverted, f), Expression.Constant(null, f.FieldType)),
                                                Expression.Field(incomingConverted, f),
                                                (f.FieldType.GetInterfaces().Any(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(Generics.IPrimaryDelta<>))) ?
                                                    Expression.Condition(Expression.Equal(Expression.Field(incomingConverted, f), Expression.Constant(null, f.FieldType)),
                                                    Expression.Constant(null, f.FieldType),
                                                    Expression.Convert(Expression.Call(Expression.Field(selfConverted, f), f.FieldType.GetMethod("ApplyDelta"), Expression.Field(incomingConverted, f)), f.FieldType))
                                                : Expression.Convert(Expression.Call(Expression.Field(selfConverted, f), f.FieldType.GetMethod("ApplyDelta"), Expression.Field(incomingConverted, f)), f.FieldType)
                                                )
                                            : Expression.Field(incomingConverted, f) // regular
                                        )
                                    ))));
                        }

                        expressions.Add(output); // return

                        RainMeadow.Debug(Expression.Block(new[] { selfConverted, incomingConverted, output }, expressions).ToString());
                        RainMeadow.Debug(Expression.Lambda<Func<OnlineState, OnlineState, OnlineState>>(Expression.Block(new[] { selfConverted, incomingConverted, output }, expressions), self, incoming).ToString());
                        applydelta = Expression.Lambda<Func<OnlineState, OnlineState, OnlineState>>(Expression.Block(new[] { selfConverted, incomingConverted, output }, expressions), self, incoming).Compile();
                    }
                }
                catch (Exception e)
                {
                    RainMeadow.Error(e);
                    throw;
                }
            }

            // c# son why must you disappoint me so often
            private Expression OrAny(params Expression[] args)
            {
                if (args.Length == 1) return args[0];
                if (args.Length == 2) return Expression.OrElse(args[0], args[1]);
                return Expression.OrElse(args[0], OrAny(args.Skip(1).ToArray()));
            }
        }
    }
}
