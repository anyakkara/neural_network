using System;
using System.Diagnostics;
using Newtonsoft.Json;
using System.IO;
using System.Threading.Tasks;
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
        int epochToDecrease = 10;

        public StudentNetwork(int[] structure)
        {
            if (structure == null || structure.Length < 2)
                throw new ArgumentException("Структура сети должна содержать минимум два слоя.");

            _structure = structure;
            _neurons = new double[structure.Length][];
            _weights = new double[structure.Length - 1][][];
            _biases = new double[structure.Length - 1][];
            _random = new Random();
            iterationCount = 0;
            speed_rate = 0.15;
            // Инициализация нейронов, весов и смещений
            for (int i = 0; i < structure.Length; i++)
            {
                _neurons[i] = new double[structure[i]];
                if (i > 0)
                {
                    _weights[i - 1] = new double[structure[i]][];
                    _biases[i - 1] = new double[structure[i]];

                    for (int j = 0; j < structure[i]; j++)
                    {
                        _weights[i - 1][j] = new double[structure[i - 1]];
                        _biases[i - 1][j] = GetRandomWeight();

                        for (int k = 0; k < structure[i - 1]; k++)
                            _weights[i - 1][j][k] = GetRandomWeight();
                    }
                }
            }
        }

        private double GetRandomWeight() => _random.NextDouble() * 2 - 1;

        protected override double[] Compute(double[] input)
        {
            if (input.Length != _structure[0])
                throw new ArgumentException("Длина входного массива должна совпадать с числом нейронов входного слоя.");


            Array.Copy(input, _neurons[0], input.Length);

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

            return _neurons[_neurons.Length - 1];
        }

        private double Sigmoid(double x) => 1.0 / (1.0 + Math.Exp(-x));

        private double SigmoidDerivative(double x) => x * (1 - x);

        public override int Train(Sample sample, double acceptableError, bool parallel)
        {
            int iterations = 0;
            double error;

            do
            {
                error = TrainIteration(sample, parallel);
                iterations++;
            } while (error > acceptableError);

            return iterations;
        }

        private double TrainIteration(Sample sample, bool parallel)
        {
            double[] output = Compute(sample.input);

            // Нахождение индекса максимального значения в массиве output
            int predictedClass = Array.IndexOf(output, output.Max());

            // Нахождение индекса максимального значения в массиве sample.Output
            int actualClass = Array.IndexOf(sample.Output, sample.Output.Max());
            // Если класс предсказан верно, возвращаем ошибку как 0 и не обновляем веса
            if (predictedClass == actualClass)
            {
                //return 0;
            }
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

            for (int i = 0; i < error.Length; i++)
                deltas[_neurons.Length - 1][i] = error[i] * SigmoidDerivative(output[i]);

            double dropoutRate = 0.0;
            int desiredThreadCount = 6; // Увеличиваем количество потоков
  
            for (int layer = _structure.Length - 2; layer > 0; layer--)
            {
                if (parallel)
                {
                    int threads = Math.Min(_structure[layer], desiredThreadCount);
                    Parallel.For(0, threads, threadIndex =>
                    {
                        // Определяем границы для каждого потока
                        int chunkSize = _structure[layer] / threads; // Размер блока для каждого потока
                        int start = threadIndex * chunkSize;   // Начало обрабатываемого блока
                        int end = (threadIndex == threads - 1) ? _structure[layer] : start + chunkSize; // Для последнего потока до конца

                        for (int neuron = start; neuron < end; neuron++)
                        {
                            double delta = 0;
                            for (int nextNeuron = 0; nextNeuron < _structure[layer + 1]; nextNeuron++)
                            {
                                delta += deltas[layer + 1][nextNeuron] * _weights[layer][nextNeuron][neuron];
                            }


                            deltas[layer][neuron] = delta * SigmoidDerivative(_neurons[layer][neuron]);
                        }
                    });


                }
                else
                {
                    for (int neuron = 0; neuron < _structure[layer]; neuron++)
                    {
                        double delta = 0;
                        for (int nextNeuron = 0; nextNeuron < _structure[layer + 1]; nextNeuron++)
                            delta += deltas[layer + 1][nextNeuron] * _weights[layer][nextNeuron][neuron];


                        deltas[layer][neuron] = delta * SigmoidDerivative(_neurons[layer][neuron]);
                    }


                }


            }

            // Обновление весов и смещений
            for (int layer = 0; layer < _weights.Length; layer++)
            {
                if (parallel)
                {
                    int threads = Math.Min(_weights[layer].Length, desiredThreadCount);
                    Parallel.For(0, threads, threadIndex =>
                    {
                        // Определяем границы для каждого потока
                        int chunkSize = _weights[layer].Length / threads; // Размер блока для каждого потока
                        int start = threadIndex * chunkSize;       // Начало обрабатываемого блока
                        int end = (threadIndex == threads - 1) ? _weights[layer].Length : start + chunkSize; // Для последнего потока до конца

                        for (int neuron = start; neuron < end; neuron++)
                        {
                            for (int prevNeuron = 0; prevNeuron < _weights[layer][neuron].Length; prevNeuron++)
                            {
                                _weights[layer][neuron][prevNeuron] +=
                                    speed_rate * deltas[layer + 1][neuron] * _neurons[layer][prevNeuron];
                            }

                            _biases[layer][neuron] += speed_rate * deltas[layer + 1][neuron];
                        }
                    });
                }
                else
                {
                    for (int neuron = 0; neuron < _weights[layer].Length; neuron++)
                    {
                        for (int prevNeuron = 0; prevNeuron < _weights[layer][neuron].Length; prevNeuron++)
                            _weights[layer][neuron][prevNeuron] += speed_rate * deltas[layer + 1][neuron] * _neurons[layer][prevNeuron];

                        _biases[layer][neuron] += speed_rate * deltas[layer + 1][neuron];
                    }

                }
            }

            return totalError / 2;
        }

        public override double TrainOnDataSet(SamplesSet samplesSet, int epochsCount, double acceptableError, bool parallel)
        {
            double sumError = 0;
            stopWatch.Restart();
            for (int epoch = 0; epoch < epochsCount; epoch++)
            {
                sumError = 0;

                foreach (var sample in samplesSet)
                {
                    sumError += TrainIteration(sample as Sample, parallel);
                }


                OnTrainProgress((double)(epoch + 1) / epochsCount, sumError, stopWatch.Elapsed);

                if (sumError <= acceptableError)
                    break;
                iterationCount++;
                if (iterationCount % epochToDecrease == 0)
                {
                    speed_rate /= 2;
                }
            }
            stopWatch.Stop();
            return sumError;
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

        // Метод для загрузки нейронной сети из файла
        public override BaseNetwork LoadFromFile(string filePath)
        {
            string json = File.ReadAllText(filePath);
            var data = JsonConvert.DeserializeObject<dynamic>(json);

            // Восстанавливаем структуру сети
            int[] structure = data.Structure.ToObject<int[]>();
            StudentNetwork network = new StudentNetwork(structure);

            // Восстанавливаем веса и смещения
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

        private double[] ApplyDropout(double[] activations, double dropoutRate)
        {
            var rand = new Random();
            for (int i = 0; i < activations.Length; i++)
            {
                if (rand.NextDouble() < dropoutRate)
                {
                    activations[i] = 0; // "выключаем" нейрон
                }
            }
            return activations;
        }


    }
}
