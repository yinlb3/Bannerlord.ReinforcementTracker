// Reinforcement Tracker - RS scoring constants read from the RS assembly.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace Bannerlord.ReinforcementTracker
{
    // Reinforcement System keeps its scoring coefficients as literals in
    // Filter_2_Main and Calculate_BalanceScore instead of settings, so they
    // are read back from the compiled method bodies. The values below are
    // only a fallback for a version whose IL cannot be parsed; when that
    // happens Extracted stays false and the UI marks the column.
    internal static class RsConstants
    {
        public const string FallbackVersion = "v3.0.9";

        public static float BalanceWeight = 0.6f;
        public static float RelationWeight = 0.3f;
        public static float BalanceWeightDebug = 0.5f;
        public static float RelationWeightDebug = 0.4f;
        public static float RandomMax = 0.10f;
        public static float RandomMean = 0.05f;
        public static float HealthyCoefficient = 0.15f;
        public static int ArmyBonus = 5;
        public static int PlayerBiasNormal = 10;
        public static int PlayerBiasDebug = 5;
        public static int EnemyBiasNormal = 5;
        public static int EnemyBiasDebug = 0;
        public static float BalanceCap = 0.8f;
        public static float ExemptThreshold = 0.65f;
        public static float SameFactionExempt = 0.3f;

        public static bool Extracted { get; private set; }

        private static bool _loaded;

        public static void Load(Type scoreType)
        {
            if (_loaded || scoreType == null)
            {
                return;
            }

            _loaded = true;
            try
            {
                ExtractFromFilter(scoreType);
                ExtractBalanceCap(scoreType);
            }
            catch (Exception ex)
            {
                Extracted = false;
                Log.Error(ex);
            }
        }

        private static void ExtractFromFilter(Type scoreType)
        {
            MethodInfo method = scoreType.GetMethod(
                "Filter_2_Main", All);
            if (method == null)
            {
                Log.Info("RS constants: Filter_2_Main missing");
                return;
            }

            List<Instr> code = IlReader.Read(method);
            List<float> floats = IlReader.FloatOperands(code);

            // The weight block is four consecutive literals: debug balance,
            // debug relation, normal balance, normal relation.
            int weightAt = FindWindow(floats, 0.5f, 0.4f, 0.6f, 0.3f);
            if (weightAt < 0)
            {
                Log.Info("RS constants: weight block not found");
                return;
            }

            int healthyAt = floats.IndexOf(0.15f);
            int exemptAt = floats.IndexOf(0.65f);
            int sameFactionAt = floats.LastIndexOf(0.3f);
            if (healthyAt < 0 || exemptAt < 0 ||
                sameFactionAt <= weightAt + 3)
            {
                Log.Info("RS constants: need or exempt literals not found");
                return;
            }

            float[] random = ReadRandomTerm(code);
            int[] playerBias = ReadBias(code, "get_PlayerReinforcementChance");
            int[] enemyBias = ReadBias(code, "get_EnemyReinforcementChance");
            int armyBonus = ReadArmyBonus(code);

            if (random == null || playerBias == null || enemyBias == null ||
                armyBonus < 0)
            {
                Log.Info("RS constants: bias or random term not found");
                return;
            }

            BalanceWeight = floats[weightAt + 2];
            RelationWeight = floats[weightAt + 3];
            BalanceWeightDebug = floats[weightAt];
            RelationWeightDebug = floats[weightAt + 1];
            HealthyCoefficient = floats[healthyAt];
            ExemptThreshold = floats[exemptAt];
            SameFactionExempt = floats[sameFactionAt];
            RandomMax = random[0];
            RandomMean = random[1];
            ArmyBonus = armyBonus;
            PlayerBiasNormal = playerBias[0];
            PlayerBiasDebug = playerBias[1];
            EnemyBiasNormal = enemyBias[0];
            EnemyBiasDebug = enemyBias[1];
            Extracted = true;

            Log.Info(
                "RS constants: weights=" + BalanceWeight + "/" +
                RelationWeight + " debug=" + BalanceWeightDebug + "/" +
                RelationWeightDebug + " random=" + RandomMax +
                " mean=" + RandomMean + " healthy=" + HealthyCoefficient +
                " army=+" + ArmyBonus + " bias=" + PlayerBiasNormal + "/" +
                PlayerBiasDebug + " enemy=" + EnemyBiasNormal + "/" +
                EnemyBiasDebug + " exempt=" + ExemptThreshold + "/" +
                SameFactionExempt);
        }

        private static void ExtractBalanceCap(Type scoreType)
        {
            MethodInfo method = scoreType.GetMethod(
                "Calculate_BalanceScore", All);
            if (method == null)
            {
                return;
            }

            List<float> floats = IlReader.FloatOperands(IlReader.Read(method));
            int at = floats.IndexOf(0.8f);
            if (at >= 0)
            {
                BalanceCap = floats[at];
            }
        }

        // random.Next(min, max) / divisor. The divisor is the float after
        // the call; the upper bound is the last int pushed before it.
        private static float[] ReadRandomTerm(List<Instr> code)
        {
            for (int i = 0; i + 4 < code.Count; i++)
            {
                if (!IsCall(code[i], "Random.Next"))
                {
                    continue;
                }

                int upper = -1;
                for (int j = i - 1; j >= 0 && j >= i - 6; j--)
                {
                    if (code[j].Op == OpCodes.Ldc_I4_S.Value)
                    {
                        upper = Convert.ToInt32((sbyte)code[j].Arg);
                        break;
                    }
                }

                if (upper < 0)
                {
                    continue;
                }

                float divisor = 0f;
                for (int j = i + 1; j < code.Count && j <= i + 6; j++)
                {
                    if (code[j].Op == OpCodes.Ldc_R4.Value)
                    {
                        divisor = Convert.ToSingle(code[j].Arg);
                        break;
                    }
                }

                if (divisor <= 0f)
                {
                    continue;
                }

                float max = (upper - 1) / divisor;
                float mean = (upper - 1) / 2f / divisor;
                return new[] { max, mean };
            }

            return null;
        }

        // Reads the two literal ints that follow a chance property call:
        // the normal branch value and the debug branch value.
        private static int[] ReadBias(List<Instr> code, string property)
        {
            for (int i = 0; i < code.Count; i++)
            {
                if (!IsCall(code[i], property))
                {
                    continue;
                }

                int normal = -1;
                int debug = -1;
                for (int j = i + 1; j < code.Count && j <= i + 10; j++)
                {
                    int value;
                    if (!TryInt(code[j], out value))
                    {
                        continue;
                    }

                    if (normal < 0)
                    {
                        normal = value;
                    }
                    else if (debug < 0 && value != normal)
                    {
                        debug = value;
                        break;
                    }
                }

                if (normal >= 0 && debug >= 0)
                {
                    return new[] { normal, debug };
                }
            }

            return null;
        }

        // The army leader bonus is the float added to the side count, a few
        // instructions after the Army.LeaderParty comparison.
        private static int ReadArmyBonus(List<Instr> code)
        {
            for (int i = 0; i < code.Count; i++)
            {
                if (!IsCall(code[i], "Army.get_LeaderParty"))
                {
                    continue;
                }

                for (int j = i + 1; j < code.Count && j <= i + 12; j++)
                {
                    if (code[j].Op != OpCodes.Ldc_R4.Value)
                    {
                        continue;
                    }

                    float value = Convert.ToSingle(code[j].Arg);
                    if (value > 0f && value <= 20f)
                    {
                        return (int)value;
                    }
                }
            }

            return -1;
        }

        private static bool IsCall(Instr ins, string name)
        {
            if (ins.Op != OpCodes.Call.Value &&
                ins.Op != OpCodes.Callvirt.Value)
            {
                return false;
            }

            MethodBase method = ins.Arg as MethodBase;
            if (method == null || method.DeclaringType == null)
            {
                return false;
            }

            return method.Name == name ||
                method.DeclaringType.Name + "." + method.Name == name;
        }

        private static bool TryInt(Instr ins, out int value)
        {
            value = 0;
            if (ins.Op == OpCodes.Ldc_I4_S.Value)
            {
                value = Convert.ToInt32((sbyte)ins.Arg);
                return true;
            }

            if (ins.Op == OpCodes.Ldc_I4.Value)
            {
                value = Convert.ToInt32(ins.Arg);
                return true;
            }

            if (ins.Op >= OpCodes.Ldc_I4_0.Value &&
                ins.Op <= OpCodes.Ldc_I4_8.Value)
            {
                value = ins.Op - OpCodes.Ldc_I4_0.Value;
                return true;
            }

            if (ins.Op == OpCodes.Ldc_I4_M1.Value)
            {
                value = -1;
                return true;
            }

            return false;
        }

        private static int FindWindow(List<float> values, params float[] want)
        {
            for (int i = 0; i + want.Length <= values.Count; i++)
            {
                bool match = true;
                for (int j = 0; j < want.Length; j++)
                {
                    if (Math.Abs(values[i + j] - want[j]) > 0.0001f)
                    {
                        match = false;
                        break;
                    }
                }

                if (match)
                {
                    return i;
                }
            }

            return -1;
        }

        private static readonly BindingFlags All =
            BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;

        internal sealed class Instr
        {
            public short Op;
            public object Arg;
        }

        // Minimal IL reader: it only decodes what the constant scan needs,
        // but it walks every operand so later instructions stay aligned.
        internal static class IlReader
        {
            private static readonly Dictionary<short, OpCode> OpCodeMap =
                BuildOpCodeMap();

            public static List<Instr> Read(MethodBase method)
            {
                List<Instr> list = new List<Instr>();
                MethodBody body = method.GetMethodBody();
                if (body == null)
                {
                    return list;
                }

                byte[] il = body.GetILAsByteArray();
                Module module = method.Module;
                int i = 0;
                while (i < il.Length)
                {
                    short code = il[i];
                    i++;
                    if (code == 0xFE)
                    {
                        code = (short)(0xFE00 | il[i]);
                        i++;
                    }

                    OpCode op;
                    if (!OpCodeMap.TryGetValue(code, out op))
                    {
                        break;
                    }

                    Instr ins = new Instr();
                    ins.Op = code;
                    ins.Arg = ReadOperand(module, il, ref i, op);
                    list.Add(ins);
                }

                return list;
            }

            public static List<float> FloatOperands(List<Instr> code)
            {
                List<float> values = new List<float>();
                for (int i = 0; i < code.Count; i++)
                {
                    if (code[i].Op == OpCodes.Ldc_R4.Value)
                    {
                        values.Add(Convert.ToSingle(code[i].Arg));
                    }
                }

                return values;
            }

            private static object ReadOperand(
                Module module,
                byte[] il,
                ref int i,
                OpCode op)
            {
                switch (op.OperandType)
                {
                    case OperandType.InlineNone:
                        return null;
                    case OperandType.ShortInlineI:
                        return (sbyte)il[i++];
                    case OperandType.InlineI:
                        {
                            int value = BitConverter.ToInt32(il, i);
                            i += 4;
                            return value;
                        }
                    case OperandType.InlineI8:
                        {
                            long value = BitConverter.ToInt64(il, i);
                            i += 8;
                            return value;
                        }
                    case OperandType.ShortInlineR:
                        {
                            float value = BitConverter.ToSingle(il, i);
                            i += 4;
                            return value;
                        }
                    case OperandType.InlineR:
                        {
                            double value = BitConverter.ToDouble(il, i);
                            i += 8;
                            return value;
                        }
                    case OperandType.ShortInlineBrTarget:
                        return (sbyte)il[i++];
                    case OperandType.ShortInlineVar:
                        return il[i++];
                    case OperandType.InlineVar:
                        {
                            short value = BitConverter.ToInt16(il, i);
                            i += 2;
                            return value;
                        }
                    case OperandType.InlineMethod:
                        return Resolve(module, il, ref i, 0);
                    case OperandType.InlineField:
                        return Resolve(module, il, ref i, 1);
                    case OperandType.InlineType:
                        return Resolve(module, il, ref i, 2);
                    case OperandType.InlineString:
                        return Resolve(module, il, ref i, 3);
                    case OperandType.InlineTok:
                        return Resolve(module, il, ref i, 4);
                    case OperandType.InlineBrTarget:
                        {
                            int value = BitConverter.ToInt32(il, i);
                            i += 4;
                            return value;
                        }
                    case OperandType.InlineSwitch:
                        {
                            int count = BitConverter.ToInt32(il, i);
                            i += 4 + 4 * count;
                            return count;
                        }
                    default:
                        return null;
                }
            }

            private static object Resolve(
                Module module,
                byte[] il,
                ref int i,
                int kind)
            {
                int token = BitConverter.ToInt32(il, i);
                i += 4;
                try
                {
                    switch (kind)
                    {
                        case 0:
                            return module.ResolveMethod(token);
                        case 1:
                            return module.ResolveField(token);
                        case 2:
                            return module.ResolveType(token);
                        case 3:
                            return module.ResolveString(token);
                        default:
                            return null;
                    }
                }
                catch
                {
                    return null;
                }
            }

            private static Dictionary<short, OpCode> BuildOpCodeMap()
            {
                Dictionary<short, OpCode> map =
                    new Dictionary<short, OpCode>();
                FieldInfo[] fields = typeof(OpCodes).GetFields(
                    BindingFlags.Public | BindingFlags.Static);
                for (int i = 0; i < fields.Length; i++)
                {
                    if (fields[i].FieldType != typeof(OpCode))
                    {
                        continue;
                    }

                    OpCode op = (OpCode)fields[i].GetValue(null);
                    map[op.Value] = op;
                }

                return map;
            }
        }
    }
}
