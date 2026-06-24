using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace SimulaciónDronApp
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("========================================================================");
            Console.WriteLine("        SIMULADOR DE TRAYECTORIA DE DRON AUTOMATIZADO (.NET + POSTGRES) ");
            Console.WriteLine("========================================================================\n");

            // PARTE C: Inicialización del ConfigurationBuilder para leer appsettings.json
            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
            IConfiguration configuration = builder.Build();
            string connectionString = configuration.GetConnectionString("CadenaDron")??"";

            // PARTE E: Solicitud y validación dinámica de datos
            Console.Write("-> Ingrese la dimensión del terreno cuadrado (N): ");
            if (!int.TryParse(Console.ReadLine(), out int n) || n < 1)
            {
                Console.WriteLine("[ERROR] La dimensión N debe ser un entero mayor o igual a 1.");
                return;
            }

            Console.Write("-> Ingrese coordenada de despegue X (Fila [0 a N-1]): ");
            if (!int.TryParse(Console.ReadLine(), out int inicioX) || inicioX < 0 || inicioX >= n)
            {
                Console.WriteLine("[ERROR] Coordenada X fuera de rango.");
                return;
            }

            Console.Write("-> Ingrese coordenada de despegue Y (Columna [0 a N-1]): ");
            if (!int.TryParse(Console.ReadLine(), out int inicioY) || inicioY < 0 || inicioY >= n)
            {
                Console.WriteLine("[ERROR] Coordenada Y fuera de rango.");
                return;
            }

            Console.WriteLine("\nCalculando trayectoria óptima recursiva...");
            SimuladorDron simulador = new SimuladorDron(n);
            
            bool exito = simulador.IniciarSimulacion(inicioX, inicioY, out int[,] matrizResultado, out List<(int X, int Y)> secuenciaPasos);

            if (!exito)
            {
                Console.WriteLine("\n[SIN SOLUCIÓN] El dron analizó los caminos pero no existe una ruta válida que cubra las parcelas alcanzables sin repetir.");
                MostrarMatriz(matrizResultado, n);
                return;
            }

            // Mostrar el mapa del recorrido exitoso en consola
            Console.WriteLine("\n[ÉXITO] Trayectoria calculada correctamente:");
            MostrarMatriz(matrizResultado, n);

            // PARTE D: Persistencia síncrona con ADO.NET y Transacciones
            long masterIdGenerated = 0;
            Console.WriteLine("\nIniciando registro seguro en la base de datos...");

            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                using (NpgsqlTransaction trans = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Insertar Cabecera (tb_master_control) con RETURNING id
                        string sqlMaster = @"INSERT INTO tb_master_control (tamano_n, despegue_x, despegue_y) 
                                             VALUES (@n, @x, @y) RETURNING id;";
                        
                        using (NpgsqlCommand cmdMaster = new NpgsqlCommand(sqlMaster, conn, trans))
                        {
                            cmdMaster.Parameters.AddWithValue("@n", n);
                            cmdMaster.Parameters.AddWithValue("@x", inicioX);
                            cmdMaster.Parameters.AddWithValue("@y", inicioY);
                            
                            masterIdGenerated = Convert.ToInt64(cmdMaster.ExecuteScalar());
                        }

                        // 2. Insertar Detalle (tb_det_log) con BUCLE WHILE (Restricción de no usar for/foreach)
                        string sqlDetalle = @"INSERT INTO tb_det_log (master_id, paso_etiqueta, posicion_x, posicion_y) 
                                              VALUES (@masterId, @etiqueta, @posX, @posY);";

                        int i = 0;
                        int cantidadMovimientos = secuenciaPasos.Count;

                        while (i < cantidadMovimientos)
                        {
                            var paso = secuenciaPasos[i];
                            int pasoReal = i; // El índice representa el número de paso real (0, 1, 2...)
                            int pasoOfuscado = 0;

                            // REGLA DE OFUSCACIÓN MATEMÁTICA
                            if (pasoReal % 2 == 0)
                            {
                                pasoOfuscado = pasoReal * 2; // Par: se multiplica por 2
                            }
                            else
                            {
                                pasoOfuscado = -pasoReal;   // Impar: se guarda negativo
                            }

                            using (NpgsqlCommand cmdDetalle = new NpgsqlCommand(sqlDetalle, conn, trans))
                            {
                                cmdDetalle.Parameters.AddWithValue("@masterId", masterIdGenerated);
                                cmdDetalle.Parameters.AddWithValue("@etiqueta", pasoOfuscado);
                                cmdDetalle.Parameters.AddWithValue("@posX", paso.X);
                                cmdDetalle.Parameters.AddWithValue("@posY", paso.Y);

                                cmdDetalle.ExecuteNonQuery();
                            }
                            
                            i++; // Incremento manual del índice obligatorio
                        }

                        trans.Commit();
                        Console.WriteLine($"-> Datos persistidos con éxito. ID de Simulación asignado: {masterIdGenerated}");
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        Console.WriteLine($"[ERROR EN BASE DE DATOS] Se realizó un Rollback. Detalle: {ex.Message}");
                        return;
                    }
                }

                // PARTE E: Reporte Inverso con Reconstrucción "En Caliente" de los últimos 5 registros
                Console.WriteLine("\n========================================================================");
                Console.WriteLine("    REPORTE INVERSO AUDITORÍA: ÚLTIMOS 5 PASOS GUARDADOS (RECONSTRUIDOS)");
                Console.WriteLine("========================================================================");

                string sqlReporte = @"SELECT id, paso_etiqueta, posicion_x, posicion_y 
                                      FROM tb_det_log 
                                      WHERE master_id = @masterId 
                                      ORDER BY id DESC LIMIT 5;";

                using (NpgsqlCommand cmdReporte = new NpgsqlCommand(sqlReporte, conn))
                {
                    cmdReporte.Parameters.AddWithValue("@masterId", masterIdGenerated);

                    using (NpgsqlDataReader reader = cmdReporte.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int idLog = reader.GetInt32(0);
                            int etiquetaOfuscada = reader.GetInt32(1);
                            int posX = reader.GetInt32(2);
                            int posY = reader.GetInt32(3);
                            
                            // INGENIERÍA INVERSA MATEMÁTICA
                            int pasoReconstruido = 0;
                            if (etiquetaOfuscada < 0)
                            {
                                pasoReconstruido = -etiquetaOfuscada; // Si era negativo, cambia el signo (impar)
                            }
                            else
                            {
                                pasoReconstruido = etiquetaOfuscada / 2; // Si era positivo, divide por 2 (par)
                            }

                            Console.WriteLine($"Reg_ID: {idLog} | Valor_BD: {etiquetaOfuscada, 4} -> PASO REAL RECONSTRUIDO: {pasoReconstruido, 2} | Ubicación: ({posX},{posY})");
                        }
                    }
                }
            }
            Console.WriteLine("\n================== FIN DE LA SIMULACIÓN Y AUDITORÍA ==================");
        }

        // Dibuja la matriz numérica ordinaria en pantalla, las libres o inalcanzables se muestran con un punto "."
        static void MostrarMatriz(int[,] matriz, int n)
        {
            for (int f = 0; f < n; f++)
            {
                for (int c = 0; c < n; c++)
                {
                    if (matriz[f, c] == -1)
                        Console.Write("   .");
                    else
                        Console.Write($"{matriz[f, c],4}");
                }
                Console.WriteLine();
            }
        }
    }
}