using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

class Program
{
    const string UsersFile = "Users.txt";
    const string PersonsFile = "Persons.csv";
    const string LogFile = "log.txt";

    class User
    {
        public string Username;
        public string Password;
        public bool Active;
    }

    class Person
    {
        public int ID;
        public string FirstName;
        public string LastName;
        public string Phone;
        public string City;
        public decimal Balance;
    }

    static List<User> Users = new List<User>();
    static List<Person> Persons = new List<Person>();

    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        LoadUsers();
        LoadPersons();

        Console.WriteLine("=== Sistema de Gestión ===");
        var currentUser = Login();
        if (currentUser == null)
        {
            Console.WriteLine("No se pudo iniciar sesión. Saliendo.");
            return;
        }

        Log($"{currentUser} inició sesión.", currentUser);

        bool exit = false;
        while (!exit)
        {
            Console.WriteLine();
            Console.WriteLine("Menú:");
            Console.WriteLine("1) Crear persona");
            Console.WriteLine("2) Listar personas");
            Console.WriteLine("3) Editar persona");
            Console.WriteLine("4) Borrar persona");
            Console.WriteLine("5) Informe por ciudad (subtotales)");
            Console.WriteLine("6) Desconectar / Cambiar usuario");
            Console.WriteLine("0) Salir");
            Console.Write("Opción: ");
            var opt = Console.ReadLine();
            Console.WriteLine();

            switch (opt)
            {
                case "1":
                    CreatePerson(currentUser);
                    break;
                case "2":
                    ListPersons();
                    break;
                case "3":
                    EditPerson(currentUser);
                    break;
                case "4":
                    DeletePerson(currentUser);
                    break;
                case "5":
                    ReportByCity();
                    break;
                case "6":
                    Log($"{currentUser} cerró sesión.", currentUser);
                    currentUser = Login();
                    if (currentUser == null)
                    {
                        Console.WriteLine("No se pudo iniciar sesión. Saliendo.");
                        exit = true;
                    }
                    else
                        Log($"{currentUser} inició sesión.", currentUser);
                    break;
                case "0":
                    Log($"{currentUser} salió del sistema.", currentUser);
                    exit = true;
                    break;
                default:
                    Console.WriteLine("Opción no válida.");
                    break;
            }
        }
    }

    #region Users & Login

    static void LoadUsers()
    {
        Users.Clear();

        if (!File.Exists(UsersFile))
        {
            File.WriteAllLines(UsersFile, new string[] {
            "valeria,12345,true",
            "anderson,12345,false"
        });
        }

        var lines = File.ReadAllLines(UsersFile);

        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            var parts = line.Split(',');

            if (parts.Length < 3) continue;

            Users.Add(new User
            {
                Username = parts[0].Trim(),
                Password = parts[1].Trim(),
                Active = parts[2].Trim().ToLower() == "true"
            });
        }

        Console.WriteLine("Usuarios cargados desde Users.txt:");
        foreach (var u in Users)
        {
            Console.WriteLine($"Usuario: {u.Username}, Password: {u.Password}, Activo: {u.Active}");
        }
    }

    static void SaveUsers()
    {
        var lines = Users.Select(u => $"{u.Username},{u.Password},{(u.Active ? "true" : "false")}");
        File.WriteAllLines(UsersFile, lines);
    }

    static string Login()
    {
        Console.WriteLine("Iniciar sesión");
        Console.Write("Usuario: ");
        var user = Console.ReadLine()?.Trim();
        var uobj = Users.FirstOrDefault(u => u.Username.Equals(user, StringComparison.OrdinalIgnoreCase));
        if (uobj == null)
        {
            Console.WriteLine("Usuario no encontrado.");
            Log($"Intento de inicio de sesión con usuario inexistente: {user}", user ?? "UNKNOWN");
            return null;
        }
        if (!uobj.Active)
        {
            Console.WriteLine("Usuario bloqueado. Contacte a un administrador para desbloquearlo.");
            Log($"Usuario intentó iniciar sesión pero está bloqueado: {user}", user);
            return null;
        }

        int attempts = 0;
        while (attempts < 3)
        {
            Console.Write("Contraseña: ");
            var pass = ReadPassword();
            if (pass == uobj.Password)
            {
                Console.WriteLine("Acceso concedido.");
                Log($"Inicio de sesión exitoso para: {user}", user);
                return uobj.Username;
            }
            else
            {
                attempts++;
                Console.WriteLine($"Contraseña incorrecta. Intentos restantes: {3 - attempts}");
                Log($"Intento de acceso fallido para: {user}", user);
            }
        }

        uobj.Active = false;
        SaveUsers();
        Console.WriteLine("Usuario bloqueado por 3 intentos fallidos.");
        Log($"Usuario bloqueado por 3 intentos fallidos: {user}", user);
        return null;
    }

    static string ReadPassword()
    {
        var pwd = "";
        ConsoleKeyInfo key;
        while ((key = Console.ReadKey(intercept: true)).Key != ConsoleKey.Enter)
        {
            if (key.Key == ConsoleKey.Backspace && pwd.Length > 0)
            {
                pwd = pwd.Substring(0, pwd.Length - 1);
                Console.Write("\b \b");
            }
            else if (!char.IsControl(key.KeyChar))
            {
                pwd += key.KeyChar;
                Console.Write("*");
            }
        }
        Console.WriteLine();
        return pwd;
    }

    #endregion

    #region Persons CRUD

    static void LoadPersons()
    {
        Persons.Clear();
        if (!File.Exists(PersonsFile))
        {

            File.WriteAllText(PersonsFile, "ID,FirstName,LastName,Phone,City,Balance\n");
            return;
        }

        var lines = File.ReadAllLines(PersonsFile);
        bool first = true;
        foreach (var line in lines)
        {
            if (first) { first = false; continue; }
            if (string.IsNullOrWhiteSpace(line)) continue;
            var parts = SplitCsv(line);
            if (parts.Length < 6) continue;
            if (!int.TryParse(parts[0], out int id)) continue;
            if (!decimal.TryParse(parts[5], NumberStyles.Any, CultureInfo.InvariantCulture, out decimal bal)) continue;

            Persons.Add(new Person
            {
                ID = id,
                FirstName = parts[1],
                LastName = parts[2],
                Phone = parts[3],
                City = parts[4],
                Balance = bal
            });
        }
    }

    static void SavePersons()
    {
        var lines = new List<string>();
        lines.Add("ID,FirstName,LastName,Phone,City,Balance");
        foreach (var p in Persons.OrderBy(pp => pp.ID))
        {
            lines.Add($"{p.ID},{EscapeCsv(p.FirstName)},{EscapeCsv(p.LastName)},{EscapeCsv(p.Phone)},{EscapeCsv(p.City)},{p.Balance.ToString(CultureInfo.InvariantCulture)}");
        }
        File.WriteAllLines(PersonsFile, lines);
    }

    static string[] SplitCsv(string line)
    {
        
        return line.Split(',');
    }

    static string EscapeCsv(string s)
    {
        if (s == null) return "";
        return s.Replace(",", ""); 
    }

    static void CreatePerson(string execUser)
    {
        Console.WriteLine("--- Crear persona ---");

        int id;
        while (true)
        {
            Console.Write("ID (dejar vacío para asignar automáticamente): ");
            var idStr = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(idStr))
            {
                id = (Persons.Count == 0) ? 1 : Persons.Max(p => p.ID) + 1;
                Console.WriteLine($"Se asignó ID: {id}");
                break;
            }
            if (!int.TryParse(idStr, out id) || id <= 0)
            {
                Console.WriteLine("El ID debe ser un número entero positivo.");
                continue;
            }
            if (Persons.Any(p => p.ID == id))
            {
                Console.WriteLine("ID ya existe. Intenta otro.");
                continue;
            }
            break;
        }

        string firstName;
        while (true)
        {
            Console.Write("Nombres: ");
            firstName = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(firstName))
            {
                Console.WriteLine("Debe ingresar nombres.");
                continue;
            }
            break;
        }

        string lastName;
        while (true)
        {
            Console.Write("Apellidos: ");
            lastName = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(lastName))
            {
                Console.WriteLine("Debe ingresar apellidos.");
                continue;
            }
            break;
        }

        string phone;
        while (true)
        {
            Console.Write("Teléfono: ");
            phone = Console.ReadLine();
            if (!IsValidPhone(phone))
            {
                Console.WriteLine("Teléfono no válido. Use solo dígitos (7-15 dígitos) o con prefijo +. Ej: 3125551234");
                continue;
            }
            break;
        }

      
        Console.Write("Ciudad: ");
        var city = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(city)) city = "Sin ciudad";

      
        decimal balance;
        while (true)
        {
            Console.Write("Saldo (balance) (número positivo): ");
            var balStr = Console.ReadLine();
            if (!decimal.TryParse(balStr, NumberStyles.Any, CultureInfo.InvariantCulture, out balance))
            {
              
                if (!decimal.TryParse(balStr, NumberStyles.Any, CultureInfo.CurrentCulture, out balance))
                {
                    Console.WriteLine("Saldo inválido. Intente de nuevo.");
                    continue;
                }
            }
            if (balance < 0)
            {
                Console.WriteLine("El saldo debe ser positivo.");
                continue;
            }
            break;
        }

        var pNew = new Person
        {
            ID = id,
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            Phone = phone.Trim(),
            City = city.Trim(),
            Balance = balance
        };
        Persons.Add(pNew);
        SavePersons();
        Console.WriteLine("Persona creada correctamente.");
        Log($"Crear persona: ID={pNew.ID}, {pNew.FirstName} {pNew.LastName}, Ciudad={pNew.City}, Saldo={pNew.Balance}", execUser);
    }

    static bool IsValidPhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return false;
        phone = phone.Trim();
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length < 7 || digits.Length > 15) return false; 
        var re = new Regex(@"^[\d\+\-\s\(\)]+$");
        return re.IsMatch(phone);
    }

    static void ListPersons()
    {
        if (Persons.Count == 0)
        {
            Console.WriteLine("No hay personas registradas.");
            return;
        }

        Console.WriteLine("ID\tNombres\tApellidos\tTeléfono\tCiudad\tSaldo");
        foreach (var p in Persons.OrderBy(p => p.ID))
        {
            Console.WriteLine($"{p.ID}\t{p.FirstName}\t{p.LastName}\t{p.Phone}\t{p.City}\t{p.Balance.ToString("N2")}");
        }
    }

    static void EditPerson(string execUser)
    {
        Console.WriteLine("--- Editar persona ---");
        Console.Write("Ingrese ID de la persona a editar: ");
        var idStr = Console.ReadLine();
        if (!int.TryParse(idStr, out int id))
        {
            Console.WriteLine("ID inválido.");
            return;
        }
        var p = Persons.FirstOrDefault(x => x.ID == id);
        if (p == null)
        {
            Console.WriteLine("Persona no encontrada.");
            return;
        }

        Console.WriteLine($"Editando ID {p.ID} - {p.FirstName} {p.LastName}");
        Console.WriteLine("Presione ENTER para mantener el valor previo.");

        Console.Write($"Nombres ({p.FirstName}): ");
        var s = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(s))
        {
            if (string.IsNullOrWhiteSpace(s))
            {
                Console.WriteLine("Nombres no puede quedar vacío. Se mantiene previo.");
            }
            else
                p.FirstName = s.Trim();
        }

        Console.Write($"Apellidos ({p.LastName}): ");
        s = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(s))
        {
            p.LastName = s.Trim();
        }

       
        Console.Write($"Teléfono ({p.Phone}): ");
        s = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(s))
        {
            if (!IsValidPhone(s))
            {
                Console.WriteLine("Teléfono inválido. Se mantiene el anterior.");
            }
            else p.Phone = s.Trim();
        }

       
        Console.Write($"Ciudad ({p.City}): ");
        s = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(s))
        {
            p.City = s.Trim();
        }

       
        Console.Write($"Saldo ({p.Balance.ToString("N2")}): ");
        s = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(s))
        {
            if (!decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal bal))
            {
                if (!decimal.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out bal))
                {
                    Console.WriteLine("Saldo inválido. Se mantiene anterior.");
                }
                else if (bal < 0)
                {
                    Console.WriteLine("Saldo debe ser positivo. Se mantiene anterior.");
                }
                else p.Balance = bal;
            }
            else
            {
                if (bal < 0) Console.WriteLine("Saldo debe ser positivo. Se mantiene anterior.");
                else p.Balance = bal;
            }
        }

        SavePersons();
        Console.WriteLine("Persona actualizada.");
        Log($"Editar persona ID={p.ID}: {p.FirstName} {p.LastName}, Tel={p.Phone}, Ciudad={p.City}, Saldo={p.Balance}", execUser);
    }

    static void DeletePerson(string execUser)
    {
        Console.WriteLine("--- Borrar persona ---");
        Console.Write("Ingrese ID de la persona a borrar: ");
        var idStr = Console.ReadLine();
        if (!int.TryParse(idStr, out int id))
        {
            Console.WriteLine("ID inválido.");
            return;
        }
        var p = Persons.FirstOrDefault(x => x.ID == id);
        if (p == null)
        {
            Console.WriteLine("Persona no encontrada.");
            return;
        }

        Console.WriteLine("Datos encontrados:");
        Console.WriteLine($"ID: {p.ID}");
        Console.WriteLine($"Nombres: {p.FirstName}");
        Console.WriteLine($"Apellidos: {p.LastName}");
        Console.WriteLine($"Teléfono: {p.Phone}");
        Console.WriteLine($"Ciudad: {p.City}");
        Console.WriteLine($"Saldo: {p.Balance.ToString("N2")}");
        Console.Write("¿Desea borrar esta persona? (S/N): ");
        var conf = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(conf) && (conf.Equals("S", StringComparison.OrdinalIgnoreCase) || conf.Equals("Y", StringComparison.OrdinalIgnoreCase)))
        {
            Persons.Remove(p);
            SavePersons();
            Console.WriteLine("Persona borrada.");
            Log($"Borrar persona ID={id}: {p.FirstName} {p.LastName}", execUser);
        }
        else
        {
            Console.WriteLine("Operación cancelada.");
            Log($"Intento de borrar persona cancelado ID={id}", execUser);
        }
    }

    #endregion

    #region Report

    static void ReportByCity()
    {
        if (Persons.Count == 0)
        {
            Console.WriteLine("No hay datos para mostrar.");
            return;
        }

        var grouped = Persons.GroupBy(p => p.City ?? "Sin ciudad")
            .OrderBy(g => g.Key);

        decimal totalGeneral = 0m;

        foreach (var g in grouped)
        {
            Console.WriteLine();
            Console.WriteLine($"Ciudad: {g.Key}");
            Console.WriteLine();
            Console.WriteLine("ID\tNombres\tApellidos\tSaldo");
            Console.WriteLine("—\t—-------------\t—------------\t—----------");
            decimal subtotal = 0m;
            foreach (var p in g.OrderBy(p => p.ID))
            {
                Console.WriteLine($"{p.ID}\t{p.FirstName}\t{p.LastName}\t{p.Balance.ToString("N2")}");
                subtotal += p.Balance;
            }
            Console.WriteLine("\t\t\t=======\n");
            Console.WriteLine($"Total: {g.Key}\t\t\t{subtotal.ToString("N2")}\n");
            totalGeneral += subtotal;
        }

        Console.WriteLine("\t\t\t=======");
        Console.WriteLine($"Total General:\t\t\t{totalGeneral.ToString("N2")}");
        Log("Generó informe por ciudad.", "SYSTEM");
    }

    #endregion

    #region Logging

    static void Log(string message, string executedBy)
    {
        var line = $"{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")} | Usuario: {executedBy} | {message}";
        try
        {
            File.AppendAllLines(LogFile, new[] { line });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error escribiendo log: {ex.Message}");
        }
    }

    #endregion
}