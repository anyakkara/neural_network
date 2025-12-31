using System;
using System.Diagnostics;
using Newtonsoft.Json;
using System.IO;
using System.Collections.Generic;
using System.Linq;

namespace NeuralNetwork1
{
    public class StudentNetwork : BaseNetwork
    {
        private readonly int[] _structure;
        private readonly double[][] _neurons;
        private readonly double[][][] _weights;
        private readonly double[][] _biases;
        private Random _random;
        public Stopwatch stopWatch = new Stopwatch();
        int iterationCount;
        double speed_rate;

        // === НОВОЕ: Инициализация Xavier/He для лучшей сходимости ===
        public StudentNetwork(int[] structure)
        {
            if (structure == null || structure.Length < 2)
                throw new ArgumentException("Структура сети должна содержать минимум два слоя.");

            _structure = structure;
            _neurons = new double[structure.Length][];
            _weights = new double[structure.Length - 1][][];
            _biases = new double[structure.Length - 1][];
            _random = new Random(42); // Фиксированный seed для воспроизводимости
            iterationCount = 0;
            speed_rate = 0.01; // === ИЗМЕНЕНО: Уменьшен learning rate с 0.2 до 0.01 ===

            // Инициализация нейронов, весов и смещений
            for (int i = 0; i < structure.Length; i++)
            {
                _neurons[i] = new double[structure[i]];
                if (i > 0)
                {
                    _weights[i - 1] = new double[structure[i]][];
                    _biases[i - 1] = new double[structure[i]];

                    // === НОВОЕ: Xavier initialization ===
                    double scale = Math.Sqrt(2.0 / (structure[i - 1] + structure[i]));

                    for (int j = 0; j < structure[i]; j++)
                    {
                        _weights[i - 1][j] = new double[structure[i - 1]];
                        _biases[i - 1][j] = 0; // Смещения инициализируем нулями

                        for (int k = 0; k < structure[i - 1]; k++)
                            _weights[i - 1][j][k] = GetRandomWeight() * scale;
                    }
                }
            }
        }

        private double GetRandomWeight() => _random.NextDouble() * 2 - 1;

        // === НОВОЕ: Нормализация входных данных ===
        private double[] NormalizeInput(double[] input)
        {
            double[] normalized = new double[input.Length];

            // Находим максимальное значение для нормализации
            double maxVal = 1.0;
            for (int i = 0; i < input.Length; i++)
            {
                if (Math.Abs(input[i]) > maxVal)
                    maxVal = Math.Abs(input[i]);
            }

            // Нормализуем к диапазону [0, 1]
            for (int i = 0; i < input.Length; i++)
            {
                normalized[i] = input[i] / maxVal;
            }

            return normalized;
        }

        public override double[] Compute(double[] input)
        {
            if (input.Length != _structure[0])
                throw new ArgumentException("Длина входного массива должна совпадать с числом нейронов входного слоя.");

            // === НОВОЕ: Нормализуем вход ===
            double[] normalizedInput = NormalizeInput(input);
            Array.Copy(normalizedInput, _neurons[0], input.Length);

            for (int layer = 1; layer < _structure.Length; layer++)
            {
                for (int neuron = 0; neuron < _structure[layer]; neuron++)
                {
                    double sum = _biases[layer - 1][neuron];
                    for (int prevNeuron = 0; prevNeuron < _structure[layer - 1]; prevNeuron++)
                        sum += _neurons[layer - 1][prevNeuron] * _weights[layer - 1][neuron][prevNeuron];

                    _neurons[layer][neuron] = Sigmoid(sum);
                }
            }

            return (double[])_neurons[_neurons.Length - 1].Clone();
        }

        private double Sigmoid(double x)
        {
            // Защита от переполнения
            if (x > 500) return 1.0;
            if (x < -500) return 0.0;
            return 1.0 / (1.0 + Math.Exp(-x));
        }

        private double SigmoidDerivative(double x) => x * (1 - x);

        public override int Train(Sample sample, double acceptableError, bool parallel)
        {
            int iterations = 0;
            double error;

            do
            {
                error = TrainIteration(sample);
                iterations++;
            } while (error > acceptableError && iterations < 10000);

            return iterations;
        }

        private double TrainIteration(Sample sample)
        {
            // === Нормализуем вход перед обучением ===
            double[] normalizedInput = NormalizeInput(sample.input);
            Array.Copy(normalizedInput, _neurons[0], sample.input.Length);

            // Прямой проход
            for (int layer = 1; layer < _structure.Length; layer++)
            {
                for (int neuron = 0; neuron < _structure[layer]; neuron++)
                {
                    double sum = _biases[layer - 1][neuron];
                    for (int prevNeuron = 0; prevNeuron < _structure[layer - 1]; prevNeuron++)
                        sum += _neurons[layer - 1][prevNeuron] * _weights[layer - 1][neuron][prevNeuron];

                    _neurons[layer][neuron] = Sigmoid(sum);
                }
            }

            double[] output = _neurons[_neurons.Length - 1];

            // Расчёт ошибки
            double[] error = new double[output.Length];
            double totalError = 0;

            for (int i = 0; i < output.Length; i++)
            {
                error[i] = sample.Output[i] - output[i];
                totalError += Math.Pow(error[i], 2);
            }

            // Обратное распространение ошибки
            double[][] deltas = new double[_structure.Length][];

            for (int i = 0; i < _structure.Length; i++)
                deltas[i] = new double[_structure[i]];

            // Дельты выходного слоя
            for (int i = 0; i < error.Length; i++)
                deltas[_neurons.Length - 1][i] = error[i] * SigmoidDerivative(output[i]);

            // Дельты скрытых слоёв
            for (int layer = _structure.Length - 2; layer > 0; layer--)
            {
                for (int neuron = 0; neuron < _structure[layer]; neuron++)
                {
                    double delta = 0;
                    for (int nextNeuron = 0; nextNeuron < _structure[layer + 1]; nextNeuron++)
                        delta += deltas[layer + 1][nextNeuron] * _weights[layer][nextNeuron][neuron];

                    deltas[layer][neuron] = delta * SigmoidDerivative(_neurons[layer][neuron]);
                }
            }

            // Обновление весов и смещений
            for (int layer = 0; layer < _weights.Length; layer++)
            {
                for (int neuron = 0; neuron < _weights[layer].Length; neuron++)
                {
                    for (int prevNeuron = 0; prevNeuron < _weights[layer][neuron].Length; prevNeuron++)
                        _weights[layer][neuron][prevNeuron] += speed_rate * deltas[layer + 1][neuron] * _neurons[layer][prevNeuron];

                    _biases[layer][neuron] += speed_rate * deltas[layer + 1][neuron];
                }
            }

            return totalError / 2;
        }

        public override double TrainOnDataSet(SamplesSet samplesSet, int epochsCount, double acceptableError, bool parallel)
        {
            double sumError = 0;
            double bestError = double.MaxValue;
            int epochsWithoutImprovement = 0;

            stopWatch.Restart();

            // === НОВОЕ: Перемешивание выборки для лучшего обучения ===
            List<Sample> samples = new List<Sample>();
            foreach (var s in samplesSet)
                samples.Add(s as Sample);

            for (int epoch = 0; epoch < epochsCount; epoch++)
            {
                sumError = 0;

                // === НОВОЕ: Перемешиваем образцы каждую эпоху ===
                Shuffle(samples);

                foreach (var sample in samples)
                {
                    sumError += TrainIteration(sample);
                }

                OnTrainProgress((double)(epoch + 1) / epochsCount, sumError, stopWatch.Elapsed);

                // === НОВОЕ: Early stopping с отслеживанием лучшего результата ===
                if (sumError < bestError)
                {
                    bestError = sumError;
                    epochsWithoutImprovement = 0;
                }
                else
                {
                    epochsWithoutImprovement++;
                }

                // Если 20 эпох без улучшения - уменьшаем learning rate
                if (epochsWithoutImprovement >= 20)
                {
                    speed_rate *= 0.5;
                    epochsWithoutImprovement = 0;
                    Console.WriteLine($"  [INFO] Learning rate уменьшен до {speed_rate:F6}");

                    // Минимальный порог learning rate
                    if (speed_rate < 0.0001)
                    {
                        Console.WriteLine("  [INFO] Learning rate слишком мал, останавливаем обучение");
                        break;
                    }
                }

                if (sumError <= acceptableError)
                    break;

                iterationCount++;
            }

            stopWatch.Stop();
            return sumError;
        }

        // === НОВОЕ: Метод перемешивания ===
        private void Shuffle<T>(List<T> list)
        {
            int n = list.Count;
            while (n > 1)
            {
                n--;
                int k = _random.Next(n + 1);
                T value = list[k];
                list[k] = list[n];
                list[n] = value;
            }
        }

        public override void SaveToFile(string filePath)
        {
            var data = new
            {
                Structure = _structure,
                Weights = _weights,
                Biases = _biases,
                Iterations = iterationCount,
                Speed = speed_rate
            };

            string json = JsonConvert.SerializeObject(data, Formatting.Indented);
            File.WriteAllText(filePath, json);
        }

        public override BaseNetwork LoadFromFile(string filePath)
        {
            string json = File.ReadAllText(filePath);
            var data = JsonConvert.DeserializeObject<dynamic>(json);

            int[] structure = data.Structure.ToObject<int[]>();
            StudentNetwork network = new StudentNetwork(structure);

            double[][][] weights = data.Weights.ToObject<double[][][]>();
            double[][] biases = data.Biases.ToObject<double[][]>();

            for (int i = 0; i < weights.Length; i++)
            {
                for (int j = 0; j < weights[i].Length; j++)
                {
                    network._weights[i][j] = weights[i][j];
                    network._biases[i][j] = biases[i][j];
                }
            }

            network.speed_rate = data.Speed.ToObject<double>();
            network.iterationCount = data.Iterations.ToObject<int>();
            network.stopWatch = new Stopwatch();
            network._random = new Random();
            return network;
        }
    }
}