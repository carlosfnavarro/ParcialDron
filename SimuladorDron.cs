using System;
using System.Collections.Generic;
using System.Linq;

namespace SimulaciónDronApp
{
    public class SimuladorDron
    {
        private int N;
        private int[,] tablero;
        private int totalAlcanzables;
        private List<(int X, int Y)> secuenciaMovimientos;

        // Vectores de movimiento en forma de "L" (Patrón 2x1)
        private readonly int[] movX = { 2, 2, -2, -2, 1, 1, -1, -1 };
        private readonly int[] movY = { 1, -1, 1, -1, 2, -2, 2, -2 };

        public SimuladorDron(int tamanoN)
        {
            N = tamanoN;
            tablero = new int[N, N];
            secuenciaMovimientos = new List<(int X, int Y)>();
            
            // Inicializar el tablero con -1 (indica casilla libre / no pisada)
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                    tablero[i, j] = -1;
        }

        // Método principal para iniciar la simulación
        public bool IniciarSimulacion(int inicioX, int inicioY, out int[,] matrizResultado, out List<(int X, int Y)> pasos)
        {
            // 1. Pre-calcular cuántas parcelas son alcanzables usando BFS (Grafo)
            CalcularAlcanzables(inicioX, inicioY);

            // 2. Colocar el dron en la posición de despegue (Paso 0)
            tablero[inicioX, inicioY] = 0;
            secuenciaMovimientos.Add((inicioX, inicioY));

            // 3. Iniciar la recursión con Backtracking desde el paso 1
            if (ResolverRutaRecursiva(inicioX, inicioY, 1))
            {
                matrizResultado = tablero;
                pasos = secuenciaMovimientos;
                return true;
            }

            matrizResultado = tablero;
            pasos = new List<(int X, int Y)>();
            return false;
        }

        // ALGORITMO RECURSIVO CON BACKTRACKING
        private bool ResolverRutaRecursiva(int x, int y, int pasoActual)
        {
            // Condición de éxito: si ya pisamos todas las parcelas alcanzables
            if (pasoActual == totalAlcanzables)
                return true;

            // Obtener destinos válidos ordenados por la Heurística de Menor Grado (Warnsdorff)
            var candidatos = ObtenerCandidatosOrdenados(x, y);

            foreach (var candidato in candidatos)
            {
                int nextX = candidato.X;
                int nextY = candidato.Y;

                // Registrar movimiento (Bloquear parcela)
                tablero[nextX, nextY] = pasoActual;
                secuenciaMovimientos.Add((nextX, nextY));

                // Llamada recursiva al siguiente paso
                if (ResolverRutaRecursiva(nextX, nextY, pasoActual + 1))
                    return true;

                // BACKTRACKING: Deshacer el paso si no llevó a la solución
                tablero[nextX, nextY] = -1;
                secuenciaMovimientos.RemoveAt(secuenciaMovimientos.Count - 1);
            }

            return false;
        }

        // HEURÍSTICA OBLIGATORIA: Ordenar candidatos por menor grado ascendente
        private List<(int X, int Y)> ObtenerCandidatosOrdenados(int x, int y)
        {
            var listaCandidatos = new List<(int X, int Y, int Grado)>();

            for (int i = 0; i < 8; i++)
                {
                int nextX = x + movX[i];
                int nextY = y + movY[i];

                if (EsMovimientoValido(nextX, nextY))
                {
                    int grado = CalcularGrado(nextX, nextY);
                    listaCandidatos.Add((nextX, nextY, grado));
                }
            }

            // Ordena primero los que tengan MENOS salidas libres (evita callejones sin salida)
            return listaCandidatos.OrderBy(c => c.Grado).Select(c => (c.X, c.Y)).ToList();
        }

        // Cuenta cuántas salidas libres tiene una parcela candidata en el siguiente paso
        private int CalcularGrado(int x, int y)
        {
            int count = 0;
            for (int i = 0; i < 8; i++)
            {
                int nextX = x + movX[i];
                int nextY = y + movY[i];
                if (EsMovimientoValido(nextX, nextY))
                    count++;
            }
            return count;
        }

        // Valida que el dron no se salga del mapa ni pise una parcela ya visitada
        private bool EsMovimientoValido(int x, int y)
        {
            return (x >= 0 && x < N && y >= 0 && y < N && tablero[x, y] == -1);
        }

        // Determina la cantidad exacta de parcelas alcanzables (Isla conectada) antes de la recursión
        private void CalcularAlcanzables(int inicioX, int inicioY)
        {
            var visitados = new bool[N, N];
            var fila = new Queue<(int X, int Y)>();

            fila.Enqueue((inicioX, inicioY));
            visitados[inicioX, inicioY] = true;
            totalAlcanzables = 0;

            while (fila.Count > 0)
            {
                var (x, y) = fila.Dequeue();
                totalAlcanzables++;

                for (int i = 0; i < 8; i++)
                {
                    int nextX = x + movX[i];
                    int nextY = y + movY[i];

                    if (nextX >= 0 && nextX < N && nextY >= 0 && nextY < N && !visitados[nextX, nextY])
                    {
                        visitados[nextX, nextY] = true;
                        fila.Enqueue((nextX, nextY));
                    }
                }
            }
        }
    }
}