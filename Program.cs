using System;
using System.Collections.Generic;
using Spectre.Console;
using System.IO;

class LogIn
{
    public string User { get; set; }
    public string Pass { get; set; }

    public LogIn(string U, string P)
    {
        User = U;
        Pass = P;
    }
}


static class Branches
{
    public static string[] Names = { "Guadalupe", "Labangon", "Mandaue" };
    public static string Root = "";
    public static string Current = "";

    public static void Setup()
    {
        Root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "LaundryMateData");

        Directory.CreateDirectory(Root);
        foreach (string n in Names)
            Directory.CreateDirectory(Path.Combine(Root, n));
    }

    public static void Enter(string name)
    {
        Current = name;
        Directory.SetCurrentDirectory(Path.Combine(Root, name));
    }
}


static class Search
{
    public static bool Matches(string text, string search)
    {
        return search == "" || text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
    }

   
    public static string Ask()
    {
        return Ask("Search customer name");
    }

    public static string Ask(string what)
    {
        Console.Write("\n" + what + " | Press Enter to go back: ");
        string s = (Console.ReadLine() ?? "").Trim();

        if (s == "") return null;
        if (s == "*") return "";
        return s;
    }
}


static class Notice
{
    public static bool Send(string customer, string orderId, string body)
    {
        string line = customer + "|" + orderId + "|" + body.Replace("\r", "").Replace("\n", "~");

        try
        {
            File.AppendAllText("Notifications.txt", line + Environment.NewLine);

           
            string[] all = File.ReadAllLines("Notifications.txt");
            string last = "";

            for (int i = all.Length - 1; i >= 0; i--)
            {
                if (all[i].Trim() != "")
                {
                    last = all[i];
                    break;
                }
            }

            StaffMenu.SaveNotificationsTable();
            return last == line;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}


static class DateSearch
{
    
    public static void Parse(string s, out int day, out int month, out int year)
    {
        System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
        System.Globalization.DateTimeStyles none = System.Globalization.DateTimeStyles.None;
        DateTime d;

        
        string[] fullDate =
        {
            "MM/dd/yyyy", "M/d/yyyy", "yyyy-MM-dd", "MM-dd-yyyy", "M-d-yyyy",
            "MMMM d, yyyy", "MMMM dd, yyyy", "MMMM d yyyy", "MMMM dd yyyy",
            "MMM d, yyyy", "MMM dd, yyyy", "MMM d yyyy", "MMM dd yyyy"
        };
        if (DateTime.TryParseExact(s, fullDate, inv, none, out d))
        {
            day = d.Day;
            month = d.Month;
            year = d.Year;
            return;
        }

       
        string[] monthYear = { "MMMM yyyy", "MMM yyyy", "MM/yyyy", "M/yyyy", "yyyy-MM", "MM-yyyy", "M-yyyy" };
        if (DateTime.TryParseExact(s, monthYear, inv, none, out d))
        {
            day = 0;
            month = d.Month;
            year = d.Year;
            return;
        }

        int y;
        if (s.Length == 4 && int.TryParse(s, out y) && y >= 1900 && y <= 2100)
        {
            day = 0;
            month = 0;
            year = y;
            return;
        }

        if (DateTime.TryParseExact(s, new string[] { "MMMM", "MMM" }, inv, none, out d))
        {
            day = 0;
            month = d.Month;
            year = 0;
            return;
        }

        throw new FormatException("Not a date: " + s);
    }

    public static string Label(int day, int month, int year)
    {
        if (day != 0) return new DateTime(year, month, day).ToString("MMMM dd, yyyy");
        if (month != 0 && year == 0) return new DateTime(2000, month, 1).ToString("MMMM") + " (all years)";
        if (month != 0) return new DateTime(year, month, 1).ToString("MMMM yyyy");
        return "Year " + year;
    }

    public static bool Matches(DateTime d, int day, int month, int year)
    {
        if (day != 0 && d.Day != day) return false;
        if (month != 0 && d.Month != month) return false;
        if (year != 0 && d.Year != year) return false;
        return true;
    }
}


static class Holding
{
    
    public const int PickupWindowDays = 3;     
    public const int BackRoomDays = 14;
    public const int FinalNoticeDays = 30;     
    public const int RetentionDays = 31;       

    const string LogFile = "UnclaimedLog.txt";

    static string[] StageNames =
    {
        "Ready for Pickup Shelf",
        "Overdue / Unclaimed Rack",
        "Back-Room Storage",
        "Retention Ended - Donate / Dispose"
    };

    public static string PolicyText()
    {
        return "Unclaimed laundry: notice after " + PickupWindowDays + " days, final notice on day " + FinalNoticeDays +
            ", donated or disposed on day " + RetentionDays + " after the pick-up schedule.";
    }

    
    public static void EnsureBaseline()
    {
        if (File.Exists(LogFile)) return;

        List<string> lines = new List<string>();
        string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);

        if (File.Exists("LaundryQueue.txt"))
        {
            string[] q = File.ReadAllLines("LaundryQueue.txt");

            for (int i = 1; i < q.Length; i++)
            {
                string[] p = q[i].Split('|');
                if (p.Length < 14 || p[8] != "Drop-off") continue;
                lines.Add(stamp + "|" + p[0] + "|" + p[1] + "|Baseline");
            }
        }

        File.WriteAllLines(LogFile, lines);
    }

    
    public static List<string[]> ReadLog()
    {
        List<string[]> list = new List<string[]>();
        if (!File.Exists(LogFile)) return list;

        foreach (string line in File.ReadAllLines(LogFile))
        {
            if (line.Trim() == "") continue;
            string[] p = line.Split('|');
            if (p.Length >= 4) list.Add(p);
        }

        return list;
    }

    public static void Write(string id, string customer, string action)
    {
        string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        File.AppendAllText(LogFile, stamp + "|" + id + "|" + customer + "|" + action + Environment.NewLine);
    }

    
    public static void WriteAt(DateTime when, string id, string customer, string action)
    {
        string stamp = when.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        File.AppendAllText(LogFile, stamp + "|" + id + "|" + customer + "|" + action + Environment.NewLine);
    }

    static HashSet<string> Finished()
    {
        HashSet<string> done = new HashSet<string>();

        foreach (string[] r in ReadLog())
            if (r[3] == "Baseline" || r[3] == "Claimed" || r[3] == "Donated / Disposed")
                done.Add(r[1]);

        return done;
    }

   
    static Dictionary<string, int> ReminderCounts()
    {
        Dictionary<string, int> counts = new Dictionary<string, int>();

        foreach (string[] r in ReadLog())
        {
            if (r[3] != "Final Reminder" && r[3] != "Unclaimed Notice") continue;
            if (counts.ContainsKey(r[1])) counts[r[1]]++;
            else counts[r[1]] = 1;
        }

        return counts;
    }

    public static bool HasFinalReminder(string id)
    {
        foreach (string[] r in ReadLog())
            if (r[1] == id && r[3] == "Final Reminder") return true;

        return false;
    }

    public static bool HasAction(string id, string action)
    {
        foreach (string[] r in ReadLog())
            if (r[1] == id && r[3] == action) return true;

        return false;
    }

    
    public static List<string[]> Held()
    {
        EnsureBaseline();

        List<string[]> list = new List<string[]>();
        if (!File.Exists("LaundryQueue.txt")) return list;

        HashSet<string> done = Finished();
        string[] lines = File.ReadAllLines("LaundryQueue.txt");

        for (int i = 1; i < lines.Length; i++)
        {
            if (lines[i].Trim() == "") continue;

            string[] p = lines[i].Split('|');
            if (p.Length < 14 || p[8] != "Drop-off" || p[5] != "Complete") continue;
            if (done.Contains(p[0])) continue;

            list.Add(p);
        }

        return list;
    }

    public static string[] Find(string id)
    {
        foreach (string[] p in Held())
            if (p[0] == id) return p;

        return null;
    }

    public static DateTime PickupDate(string[] p)
    {
        System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
        System.Globalization.DateTimeStyles none = System.Globalization.DateTimeStyles.None;
        DateTime d;

        if (DateTime.TryParseExact(p[13].Trim(), "MMM dd, yyyy hh:mm tt", inv, none, out d)) return d;
        if (DateTime.TryParseExact(p[9], "yyyy-MM-dd", inv, none, out d)) return d;
        return DateTime.Now;
    }

    public static int DaysOver(string[] p)
    {
        int n = (DateTime.Now.Date - PickupDate(p).Date).Days;
        return n < 0 ? 0 : n;
    }

    public static bool IsFinalReminderTime(string[] p)
    {
        return DaysOver(p) >= FinalNoticeDays && !IsCapped(p);
    }

 
    static HashSet<string> ForcedUnclaimed()
    {
        HashSet<string> s = new HashSet<string>();
        foreach (string[] r in ReadLog())
            if (r[3] == "Unclaimed") s.Add(r[1]);
        return s;
    }

   
    public static Dictionary<string, DateTime> LateEntries()
    {
        Dictionary<string, DateTime> d = new Dictionary<string, DateTime>();
        System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;

        foreach (string[] r in ReadLog())
        {
            if (r[3] != "Late Entry") continue;

            DateTime t;
            if (DateTime.TryParseExact(r[0], "yyyy-MM-dd HH:mm", inv, System.Globalization.DateTimeStyles.None, out t))
                d[r[1]] = t;
        }

        return d;
    }

    public static bool IsCapped(string[] p)
    {
        Dictionary<string, DateTime> late = LateEntries();
        return late.ContainsKey(p[0]) && (DateTime.Now.Date - late[p[0]].Date).Days < RetentionDays;
    }

 
    public static DateTime RetentionDate(string[] p)
    {
        Dictionary<string, DateTime> late = LateEntries();
        if (late.ContainsKey(p[0])) return late[p[0]].AddDays(RetentionDays);
        return PickupDate(p).AddDays(RetentionDays);
    }

    public static string StageName(int stage)
    {
        return StageNames[stage];
    }

    static int StageIndex(string[] p, HashSet<string> forced, Dictionary<string, DateTime> late)
    {
        int days = DaysOver(p);
        if (days < PickupWindowDays) return forced.Contains(p[0]) ? 1 : 0;  
        if (days < BackRoomDays) return 1;
        if (days < RetentionDays) return 2;

        if (late.ContainsKey(p[0]) && (DateTime.Now.Date - late[p[0]].Date).Days < RetentionDays) return 2;

        return 3;
    }

   
    public static int StageOf(string[] p)
    {
        return StageIndex(p, ForcedUnclaimed(), LateEntries());
    }

    static int Ticket(string[] p)
    {
        int n;
        return int.TryParse(p[0], out n) ? n : 0;
    }

    
    public static void AutoMessages()
    {
        foreach (string[] p in Held())
        {
            int days = DaysOver(p);

            
            if (days >= PickupWindowDays && !HasAction(p[0], "Unclaimed Notice"))
                SendNotice(p, false);

           
            if (days >= FinalNoticeDays && !IsCapped(p) && !HasAction(p[0], "Final Reminder"))
                SendNotice(p, true);
        }
    }

   
    public static bool SendNotice(string[] p, bool final)
    {
        int days = DaysOver(p);
        DateTime until = RetentionDate(p);
        List<string> lines = new List<string>();

        if (final)
        {
            lines.Add("FINAL REMINDER");
            lines.Add("Order ID: " + p[0]);
            lines.Add("Your laundry has not been picked up. This is your final notice.");
            lines.Add("It will be donated or disposed on " + until.ToString("MMMM dd, yyyy") + ". Please pick it up before then.");
        }
        else
        {
            lines.Add("UNCLAIMED LAUNDRY NOTICE");
            lines.Add("Order ID: " + p[0]);
            lines.Add("Your laundry was not picked up and is now unclaimed (" + days + " days after the schedule).");
            lines.Add("Please pick it up before " + until.ToString("MMMM dd, yyyy") + ", when it will be donated or disposed.");
        }

        bool ok = Notice.Send(p[1], p[0], "REMINDER:" + string.Join("~", lines));
        if (!ok) return false;     

        Write(p[0], p[1], final ? "Final Reminder" : "Unclaimed Notice");

        string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        File.AppendAllText(Path.Combine(Branches.Root, "OwnerAlerts.txt"),
            stamp + "|" + Branches.Current + "|" + p[0] + "|" + p[1] + "|" + (final ? "FINAL" : "UNCLAIMED") + "|" + days + Environment.NewLine);

        return true;
    }

    public static List<Table> BuildTables(string search)
    {
        List<string[]> held = Held();
        Dictionary<string, int> reminders = ReminderCounts();
        HashSet<string> forced = ForcedUnclaimed();
        Dictionary<string, DateTime> late = LateEntries();
        List<Table> tables = new List<Table>();

        for (int s = 0; s < StageNames.Length; s++)
        {
            List<string[]> items = new List<string[]>();

            foreach (string[] p in held)
                if (StageIndex(p, forced, late) == s && Search.Matches(p[1], search)) items.Add(p);

            if (s == 0) items.Sort((a, b) => string.Compare(a[1], b[1], StringComparison.OrdinalIgnoreCase));
            else items.Sort((a, b) => Ticket(a).CompareTo(Ticket(b)));

            var table = new Table();
            table.Border(TableBorder.Rounded);
            table.Title("[bold yellow]" + StageNames[s] + " (" + items.Count + ")[/]");
            table.AddColumn("Order ID");
            table.AddColumn("Customer");
            table.AddColumn("Contact Number");
            table.AddColumn("Drop-off Date");
            table.AddColumn("Pick-up Schedule");
            table.AddColumn("Days Overdue");
            table.AddColumn("Itemtype");
            table.AddColumn("Load");
            table.AddColumn("Reminders Sent");

            foreach (string[] p in items)
            {
                int rem = reminders.ContainsKey(p[0]) ? reminders[p[0]] : 0;

                table.AddRow(p[0], Markup.Escape(p[1]), Markup.Escape(p[11]), p[9], Markup.Escape(p[13]),
                    DaysOver(p).ToString(), Markup.Escape(p[7]), p[12] + "kg", rem.ToString());
            }

            if (items.Count == 0) table.Caption("[grey]Empty[/]");

            tables.Add(table);
        }

        return tables;
    }

    public static void SaveTable()
    {
        TableFile.SaveMany("UnclaimedTable.txt", BuildTables(""));
    }
}


static class SampleData
{
    static string[][] CustomerNames =
    {
        new string[] { "Maria Santos", "Jose Reyes", "Ana Cruz", "Mark Villanueva", "Liza Gomez", "Paolo Navarro", "Grace Tan" },
        new string[] { "Rosa Abella", "Carlo Mendoza", "Jenny Lim", "Rico Torres", "Nina Castro", "Ben Ramos", "Tess Aguilar" },
        new string[] { "Lea Bautista", "Noel Garcia", "Cathy Flores", "Dan Pascual", "Joy Salazar", "Eric Dizon", "Mila Soriano" }
    };

    static string[][] StaffNames =
    {
        new string[] { "Carla Mendez", "Rey Bautista", "Lorna Diaz" },
        new string[] { "Joanna Uy", "Marlon Pineda", "Evelyn Cabral" },
        new string[] { "Sheila Ong", "Ronnie Lacson", "Merly Quino" }
    };

    static string[] Positions = { "Cashier", "Washer", "Folder" };

    static string[][] AssetStatus =
    {
        new string[] { "Good", "Working", "Accurate", "Complete" },
        new string[] { "Working", "Good", "Calibrated", "Complete" },
        new string[] { "Good condition", "Working", "Accurate", "Complete" }
    };

    static string[] Items = { "Standard", "BedLinen", "HeavyCurtain" };


    static DateTime[] SampleDates =
    {
        new DateTime(2024, 1, 4),
        new DateTime(2024, 1, 5),
        new DateTime(2025, 3, 16),
        new DateTime(2025, 3, 25),
        DateTime.Now.Date.AddDays(-6),   
        DateTime.Now.Date.AddDays(-1)      
    };

    const int OrdersPerYear = 7;
    const int FirstDateOrders = 4;     

    static int YearIndex(DateTime d)
    {
        return d.Year - 2024;
    }

    const string SampleMarker = "SampleDataV5.txt";

    
    static string[] BranchDataFiles =
    {
        "LaundryQueue.txt", "IDCounter.txt", "Staff.txt", "Attendance.txt", "UnclaimedLog.txt",
        "Notifications.txt", "RemovedCustomers.txt", "WashingMachine.txt", "SampleDataLoaded.txt", "SampleDataV3.txt", "SampleDataV4.txt"
    };

    
    public static void LoadAll()
    {
        try
        {
            bool rebuild = false;

            for (int b = 0; b < Branches.Names.Length; b++)
            {
                if (!File.Exists(Path.Combine(Branches.Root, Branches.Names[b], SampleMarker)))
                    rebuild = true;
            }

            if (!rebuild) return;

          
            string alerts = Path.Combine(Branches.Root, "OwnerAlerts.txt");
            if (File.Exists(alerts)) File.Delete(alerts);

            for (int b = 0; b < Branches.Names.Length; b++)
            {
                Branches.Enter(Branches.Names[b]);

                foreach (string f in BranchDataFiles)
                    if (File.Exists(f)) File.Delete(f);

                foreach (string f in Directory.GetFiles(".", "Inventory_*.txt"))
                    File.Delete(f);

                AddOrders(b);
                AddStaffAndAttendance(b);
                AddInventory(b);

                File.WriteAllText(SampleMarker, "Sample data: 7 orders per year (21 per branch) on Jan 4-5 2024, Mar 16 and 25 2025, and 6 and 1 days before today (2026): 3 overdue + 3 ready for pickup per branch.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Sample data error: " + ex.Message);
            Console.ReadKey();
        }
    }

    static void AddOrders(int b)
    {
        
        int lastCus = 0;
        int lastOrd = 0;

        if (File.Exists("IDCounter.txt"))
        {
            string[] id = File.ReadAllLines("IDCounter.txt");
            int x, z;
            if (id.Length >= 2 && int.TryParse(id[0], out x) && int.TryParse(id[1], out z))
            {
                lastCus = x;
                lastOrd = z;
            }
        }

        bool newFile = !File.Exists("LaundryQueue.txt");
        StreamWriter writer = new StreamWriter("LaundryQueue.txt", true);

        if (newFile)
            writer.WriteLine("OrderID|Customer|MachineID|TotalCost|PaymentStatus|OrderStatus|Option|ItemType|ServiceType|Date|CustomerID|Contact|Load|Pickup");

        System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;

       
        List<string[]> dropOffs = new List<string[]>();
        List<string> notes = new List<string>();

        int total = OrdersPerYear * 3;

        for (int i = 0; i < total; i++)
        {
            int yi = i / OrdersPerYear;                 
            int j = i % OrdersPerYear;                  
            bool firstDate = j < FirstDateOrders;       

            DateTime date = SampleDates[yi * 2 + (firstDate ? 0 : 1)];
            int slot = firstDate ? j : j - FirstDateOrders;

           
            DateTime pickDate = date.AddHours(9 + slot);
            bool isDrop = yi == 2 ? j != FirstDateOrders - 1 : (i + b) % 2 == 0;     

            string service = isDrop ? "Drop-off" : "Onsite";
            string item = Items[(i + b) % 3];
            double load = 3 + (i * 3 + b * 4) % 14 + (i % 2 == 0 ? 0.5 : 0);
            bool ironing = isDrop && item == "Standard" && i % 2 == 1;

            double rate;
            if (!isDrop) rate = item == "Standard" ? 30 : (item == "BedLinen" ? 40 : 45);
            else if (item == "Standard") rate = ironing ? 65 : 40;
            else rate = item == "BedLinen" ? 50 : 55;

            double cost = load * rate;

            string name = isDrop ? CustomerNames[b][(i * 2 + b) % 7] : "Walk-in";
            string contact = isDrop ? "09" + (170000000 + b * 3100000 + i * 410000 + i * 8317) : "----";
            string option = ironing ? "Ironing" : "Folding";
            string pickup = isDrop ? pickDate.ToString("MMM dd, yyyy hh:mm tt", inv) : "-";
            int machine = 1 + (i + yi + b) % 6;

            lastCus++;
            lastOrd++;

            string[] row =
            {
                lastOrd.ToString(), name, machine.ToString(), cost.ToString("f2"),
                "Payment Complete.", "Complete", option, item, service,
                date.ToString("yyyy-MM-dd", inv), lastCus.ToString(), contact, load.ToString(), pickup
            };

            writer.WriteLine(string.Join("|", row));

            if (isDrop)
            {
                dropOffs.Add(new string[] { lastOrd.ToString(), name, yi.ToString(), pickDate.ToString("yyyy-MM-dd HH:mm", inv) });

               
                notes.Add(name + "|" + lastOrd + "|" + StaffMenu.BuildRowReceipt(row, false).Replace("\r", "").Replace("\n", "~"));
                notes.Add(name + "|" + lastOrd + "|COMPLETE:" + StaffMenu.BuildRowReceipt(row, true).Replace("\r", "").Replace("\n", "~"));
            }
        }

        writer.Close();

        File.AppendAllLines("Notifications.txt", notes);

        StreamWriter idWriter = new StreamWriter("IDCounter.txt");
        idWriter.WriteLine(lastCus);
        idWriter.WriteLine(lastOrd);
        idWriter.Close();

        AddHoldingLog(b, dropOffs);
    }

   
    static void AddHoldingLog(int b, List<string[]> dropOffs)
    {
        File.AppendAllText("UnclaimedLog.txt", "");     

        System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
        int oldOnes = 0;

        foreach (string[] d in dropOffs)
        {
            int yi = int.Parse(d[2]);
            if (yi >= 2) continue;                      

            DateTime pickup = DateTime.ParseExact(d[3], "yyyy-MM-dd HH:mm", inv);
            int mode = oldOnes % 3;

            if (mode == 0)
            {
                Holding.WriteAt(pickup.AddDays(1), d[0], d[1], "Claimed");
            }
            else if (mode == 2)
            {
                if (b == 1)
                {
                    Holding.WriteAt(pickup.AddDays(Holding.FinalNoticeDays), d[0], d[1], "Final Reminder");
                    Holding.WriteAt(pickup.AddDays(Holding.RetentionDays), d[0], d[1], "Donated / Disposed");
                }
                else
                {
                    Holding.WriteAt(pickup.AddDays(1), d[0], d[1], "Claimed");
                }
            }
           

            oldOnes++;
        }
    }

    static void AddStaffAndAttendance(int b)
    {
        BranchManagerMenu bm = new BranchManagerMenu();

        List<string[]> staff = bm.LoadStaff();

        for (int s = 0; s < 3; s++)
        {
            bool exists = false;
            foreach (string[] row in staff)
                if (row[0] == StaffNames[b][s]) exists = true;

            if (!exists) staff.Add(new string[] { StaffNames[b][s], Positions[s] });
        }

        bm.SaveStaff(staff);

       
        List<string[]> all = bm.LoadAttendance();

        for (int k = 0; k < SampleDates.Length; k++)
        {
            string day = SampleDates[k].ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            int yi = YearIndex(SampleDates[k]);

            for (int s = 0; s < 3; s++)
            {
                string name = StaffNames[b][s];

                bool exists = false;
                foreach (string[] r in all)
                    if (r[0] == day && r[1] == name) exists = true;

                if (exists) continue;

                string status = (k + yi + s + b) % 5 == 0 ? "Absent" : "Present";
                all.Add(new string[] { day, name, status });
            }
        }

        bm.SaveAttendance(all);
    }

    static void AddInventory(int b)
    {
        for (int k = 0; k < SampleDates.Length; k++)
        {
            DateTime date = SampleDates[k];
            int y = YearIndex(date);
            string fileName = "Inventory_" + date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) + ".txt";

            if (File.Exists(fileName)) continue;

            int detergent = (k * 3 + y * 2 + b * 5) % 13;
            int fabcon = (k * 2 + y * 3 + b * 4 + 1) % 12;
            int bags = (k * 4 + y + b * 3 + 2) % 12;
            int hangers = 20 + (k * 7 + y * 5 + b * 3) % 40;
            int bleach = (k + y * 4 + b * 2 + 3) % 12;

            string statusMachine = AssetStatus[b][0];
            string statusIron = ((k + y + b) % 5 == 0) ? "Needs repair" : AssetStatus[b][1];
            string statusScale = AssetStatus[b][2];
            string statusBasket = AssetStatus[b][3];

            var supplies = new Table();
            supplies.Border(TableBorder.Rounded);
            supplies.Title("Supplies");
            supplies.AddColumn("Item");
            supplies.AddColumn("Unit");
            supplies.AddColumn("Required");
            supplies.AddColumn("On Hand");
            supplies.AddColumn("Needed");
            supplies.AddRow("Detergent", "kg", "10", detergent.ToString(), Math.Max(0, 10 - detergent).ToString());
            supplies.AddRow("Fabric Conditioner", "bottle", "10", fabcon.ToString(), Math.Max(0, 10 - fabcon).ToString());
            supplies.AddRow("Plastic Bag", "roll", "10", bags.ToString(), Math.Max(0, 10 - bags).ToString());
            supplies.AddRow("Hangers", "piece", "50", hangers.ToString(), Math.Max(0, 50 - hangers).ToString());
            supplies.AddRow("Bleach", "bottle", "10", bleach.ToString(), Math.Max(0, 10 - bleach).ToString());

            var assets = new Table();
            assets.Border(TableBorder.Rounded);
            assets.Title("Fixed Assets");
            assets.AddColumn("Asset");
            assets.AddColumn("Status");
            assets.AddRow("Washing Machine", statusMachine);
            assets.AddRow("Iron", statusIron);
            assets.AddRow("Weighing Scale", statusScale);
            assets.AddRow("Basket", statusBasket);

            StreamWriter writer = new StreamWriter(fileName);
            IAnsiConsole fileConsole = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Ansi = AnsiSupport.No,
                ColorSystem = ColorSystemSupport.NoColors,
                Out = new AnsiConsoleOutput(writer)
            });
            fileConsole.Profile.Width = 100;
            fileConsole.Write(supplies);
            fileConsole.WriteLine();
            fileConsole.Write(assets);
            writer.Close();
        }
    }
}

static class TableFile
{
    static IAnsiConsole Open(StreamWriter writer)
    {
        IAnsiConsole fileConsole = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.No,
            ColorSystem = ColorSystemSupport.NoColors,
            Out = new AnsiConsoleOutput(writer)
        });
        fileConsole.Profile.Width = 250;
        return fileConsole;
    }

    public static void Save(string fileName, Table table)
    {
        StreamWriter writer = new StreamWriter(fileName);
        Open(writer).Write(table);
        writer.Close();
    }

    public static void SaveMany(string fileName, List<Table> tables)
    {
        StreamWriter writer = new StreamWriter(fileName);
        IAnsiConsole fileConsole = Open(writer);

        foreach (Table t in tables)
        {
            fileConsole.Write(t);
            fileConsole.WriteLine();
        }

        writer.Close();
    }
}

static class Input
{
    public static int ReadInt(string label)
    {
        int n;
        Console.Write(label);
        while (!int.TryParse(Console.ReadLine(), out n) || n < 0)
            Console.Write("Invalid number. " + label);
        return n;
    }

  
    public static int ReadIntBack(string label)
    {
        Console.Write(label);

        while (true)
        {
            string s = (Console.ReadLine() ?? "").Trim();
            if (s == "") return -1;

            int n;
            if (int.TryParse(s, out n) && n >= 0) return n;

            Console.Write("Invalid number. " + label);
        }
    }

    public static double ReadDouble(string label)
    {
        double n;
        Console.Write(label);
        while (!double.TryParse(Console.ReadLine(), out n) || n <= 0)
            Console.Write("Invalid number. " + label);
        return n;
    }

    public static DateTime ReadDateTime(string label)
    {
        DateTime d;
        Console.Write(label);
        while (!DateTime.TryParse(Console.ReadLine(), out d))
            Console.Write("Invalid date. " + label);
        return d;
    }

    public static string ReadText(string label)
    {
        Console.Write(label);
        string s = Console.ReadLine().Trim().Replace("|", " ");
        while (s == "")
        {
            Console.Write("Cannot be empty. " + label);
            s = Console.ReadLine().Trim().Replace("|", " ");
        }
        return s;
    }

    public static string ReadItem()
    {
        Console.Write("\nType of Item (Standard || BedLinen || HeavyCurtain): ");
        while (true)
        {
            string s = Console.ReadLine().Trim().ToLower();
            if (s == "standard") return "Standard";
            if (s == "bedlinen") return "BedLinen";
            if (s == "heavycurtain") return "HeavyCurtain";
            Console.Write("Invalid item. Type Standard, BedLinen or HeavyCurtain: ");
        }
    }
}

static class AttendanceReport
{
    
    public static void Show(List<string[]> all)
    {
        List<string[]> rows = new List<string[]>();
        foreach (string[] r in all)
            if (r.Length >= 3 && r[0].Length >= 10) rows.Add(r);

        if (rows.Count == 0)
        {
            AnsiConsole.Clear();
            Console.WriteLine("No attendance records yet.");
            Console.ReadKey();
            return;
        }

        rows.Sort((a, b) =>
        {
            int c = string.Compare(a[0], b[0], StringComparison.Ordinal);
            return c != 0 ? c : string.Compare(a[1], b[1], StringComparison.Ordinal);
        });

        int day = 0;
        int month = 0;
        int year = 0;
        string label = "All records";

        while (true)
        {
            AnsiConsole.Clear();
            AnsiConsole.MarkupLine("[bold yellow]Attendance - " + Markup.Escape(label) + "[/]\n");

            List<string[]> shown = new List<string[]>();

            foreach (string[] r in rows)
            {
                DateTime d;

                if (!DateTime.TryParseExact(r[0], "yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out d))
                    continue;

                if (!DateSearch.Matches(d, day, month, year)) continue;

                shown.Add(r);
            }

            if (shown.Count == 0)
                AnsiConsole.MarkupLine("[grey]No attendance record found for " + Markup.Escape(label) + ".[/]");
            else
                Print(shown);

            Console.Write("\nSearch date | Press Enter to go back: ");
            string s = (Console.ReadLine() ?? "").Trim();

            if (s == "") break;

            try
            {
                DateSearch.Parse(s, out day, out month, out year);
                label = DateSearch.Label(day, month, year);
            }
            catch (FormatException)
            {
                Console.WriteLine("Invalid date. Try something like: 03/09/2025, March 9, 2025 or March 2025");
                Console.WriteLine("Press any key and try again.");
                Console.ReadKey();
            }
        }
    }

    static void Print(List<string[]> rows)
    {
        SortedDictionary<string, int[]> sum = new SortedDictionary<string, int[]>();
        string currentDay = "";
        Table table = null;
        int present = 0;
        int absent = 0;

        foreach (string[] r in rows)
        {
            if (r[0] != currentDay)
            {
                if (table != null)
                {
                    table.Caption("Present: " + present + "   Absent: " + absent);
                    AnsiConsole.Write(table);
                    AnsiConsole.WriteLine();
                }

                currentDay = r[0];
                present = 0;
                absent = 0;

                DateTime d;
                string title = DateTime.TryParse(currentDay, out d) ? d.ToString("MMMM dd, yyyy") : currentDay;

                table = new Table();
                table.Border(TableBorder.Rounded);
                table.Title("[bold yellow]" + title + "[/]");
                table.AddColumn("Name");
                table.AddColumn("Status");
            }

            table.AddRow(Markup.Escape(r[1]), r[2] == "Present" ? "[green]Present[/]" : "[red]Absent[/]");

            if (r[2] == "Present") present++; else absent++;

            string key = r[0].Substring(0, 4) + "|" + r[1];
            if (!sum.ContainsKey(key)) sum[key] = new int[2];
            if (r[2] == "Present") sum[key][0]++; else sum[key][1]++;
        }

        table.Caption("Present: " + present + "   Absent: " + absent);
        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();

        SortedDictionary<string, bool> yearSet = new SortedDictionary<string, bool>();
        SortedDictionary<string, SortedDictionary<string, int[]>> byName = new SortedDictionary<string, SortedDictionary<string, int[]>>();

        foreach (var s in sum)
        {
            string[] k = s.Key.Split('|');
            yearSet[k[0]] = true;

            if (!byName.ContainsKey(k[1]))
                byName[k[1]] = new SortedDictionary<string, int[]>();

            byName[k[1]][k[0]] = s.Value;
        }

        var yearly = new Table();
        yearly.Border(TableBorder.Rounded);
        yearly.Title("[bold yellow]Summary per Year[/]");
        yearly.AddColumn("Name");

        foreach (var y in yearSet)
            yearly.AddColumn(y.Key + " (Present / Absent)");

        yearly.AddColumn("Total Present");
        yearly.AddColumn("Total Absent");

        foreach (var n in byName)
        {
            List<string> cells = new List<string>();
            cells.Add(Markup.Escape(n.Key));

            int totalP = 0;
            int totalA = 0;

            foreach (var y in yearSet)
            {
                if (n.Value.ContainsKey(y.Key))
                {
                    int[] v = n.Value[y.Key];
                    cells.Add(v[0] + " / " + v[1]);
                    totalP += v[0];
                    totalA += v[1];
                }
                else
                {
                    cells.Add("-");
                }
            }

            cells.Add(totalP.ToString());
            cells.Add(totalA.ToString());

            yearly.AddRow(cells.ToArray());
        }

        AnsiConsole.Write(yearly);
    }
}

class AdminMenu
{
    
    public void AMenuScreeen()
    {
        while (true)
        {
            AnsiConsole.Clear();
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("              Welcome LaundryMate!            ");
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("\n  [1] Branches");
            Console.WriteLine("  [2] Overall Sales Report (Compare Branches)");
            Console.WriteLine("  [3] Unclaimed Laundry");
            Console.WriteLine("  [4] Log Out");

            Console.Write("\nEnter your choice: ");
            string num = Console.ReadLine();

            if (num == "1") BranchesMenu();
            else if (num == "2") OverallReport();
            else if (num == "3") UnclaimedAll();
            else if (num == "4") break;
            else
            {
                Console.WriteLine("Invalid choice.");
                Console.WriteLine("Press any key and try again.");
                Console.ReadKey();
            }
        }
    }

   
    public void UnclaimedAll()
    {
        while (true)
        {
            AnsiConsole.Clear();
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("              Unclaimed Laundry               ");
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("\nSelect branch:\n");

            for (int i = 0; i < Branches.Names.Length; i++)
                Console.WriteLine("  [" + (i + 1) + "] " + Branches.Names[i]);

            int back = Branches.Names.Length + 1;
            Console.WriteLine("  [" + back + "] Back");

            Console.Write("\nEnter your choice: ");
            int pick;

            if (!int.TryParse((Console.ReadLine() ?? "").Trim(), out pick) || pick < 1 || pick > back)
            {
                Console.WriteLine("Invalid choice.");
                Console.WriteLine("Press any key and try again.");
                Console.ReadKey();
                continue;
            }

            if (pick == back) break;

            Branches.Enter(Branches.Names[pick - 1]);

          
            while (new BranchManagerMenu().DisposeLaundry()) { }
        }
    }

    
    public void BranchesMenu()
    {
        while (true)
        {
            AnsiConsole.Clear();
            Console.WriteLine("================================");
            Console.WriteLine("          Select Branch         ");
            Console.WriteLine("================================");
            Console.WriteLine();

            for (int i = 0; i < Branches.Names.Length; i++)
                Console.WriteLine((i + 1) + ". " + Branches.Names[i]);

            int back = Branches.Names.Length + 1;
            Console.WriteLine(back + ". Back");

            Console.Write("\nEnter your choice: ");

            try
            {
                int pick = int.Parse(Console.ReadLine());

                if (pick < 1 || pick > back)
                    throw new ArgumentOutOfRangeException("choice");

                if (pick == back) break;

                BranchOptions(Branches.Names[pick - 1]);
            }
            catch (FormatException)
            {
                Console.WriteLine("Invalid choice. Please enter a number.");
                Console.ReadKey();
            }
            catch (OverflowException)
            {
                Console.WriteLine("Invalid choice. The number is too big.");
                Console.ReadKey();
            }
            catch (ArgumentOutOfRangeException)
            {
                Console.WriteLine("Invalid choice. Choose from 1 to " + back + ".");
                Console.ReadKey();
            }
        }
    }

   
    public void BranchOptions(string branch)
    {
        Branches.Enter(branch);

        while (true)
        {
            AnsiConsole.Clear();
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("            Branch: " + branch);
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("\n  [1] Manage Account");
            Console.WriteLine("  [2] View Inventory");
            Console.WriteLine("  [3] View Attendance");
            Console.WriteLine("  [4] Sales Report");
            Console.WriteLine("  [5] Back to Branches");

            Console.Write("\nEnter your choice: ");
            string num = Console.ReadLine();

            if (num == "1") ManageAccount();
            else if (num == "2") ViewInventory();
            else if (num == "3") AttendanceReport.Show(new BranchManagerMenu().LoadAttendance());
            else if (num == "4") SalesReport();
            else if (num == "5") break;
            else
            {
                Console.WriteLine("Invalid choice.");
                Console.WriteLine("Press any key and try again.");
                Console.ReadKey();
            }
        }
    }

    public void ManageAccount()
    {
        while (true)
        {
            AnsiConsole.Clear();
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("        Manage Account - " + Branches.Current);
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("\n  [1] Add Account");
            Console.WriteLine("  [2] View Accounts");
            Console.WriteLine("  [3] Remove Account");
            Console.WriteLine("  [4] Back");

            Console.Write("\nEnter your choice: ");
            string num = Console.ReadLine();

            if (num == "1") AddAccount();
            else if (num == "2") ViewAccounts();
            else if (num == "3") RemoveAccount();
            else if (num == "4") break;
            else
            {
                Console.WriteLine("Invalid choice.");
                Console.ReadKey();
            }
        }
    }

   
    static string AccountsFile()
    {
        return Path.Combine(Branches.Root, "Accounts.txt");
    }

   
    bool UsernameTaken(string user, string branch)
    {
        if (user.ToLower() == "owner") return true;

        foreach (string[] a in LoadAccounts())
            if (a[0].ToLower() == user.ToLower() && a[3] == branch) return true;

        return false;
    }

    public void AddAccount()
    {
        AnsiConsole.Clear();
        Console.WriteLine("Adding an account for branch: " + Branches.Current + "\n");

        Console.Write("Enter Username: ");
        string user = Console.ReadLine().Trim().Replace("|", " ");
        Console.Write("Enter Password: ");
        string pass = Console.ReadLine().Trim().Replace("|", " ");

        Console.WriteLine("\nRole:  [1] Branch Manager   [2] Staff");
        Console.Write("Choose role: ");
        string r = Console.ReadLine();

        if (user == "" || pass == "" || (r != "1" && r != "2"))
        {
            Console.WriteLine("Invalid input. Account not added.");
            Console.ReadKey();
            return;
        }

        List<string[]> accounts = LoadAccounts();

        
        bool pairTaken = false;
        foreach (string[] a in accounts)
            if (a[0].ToLower() == user.ToLower() && a[1] == pass) pairTaken = true;

        if (UsernameTaken(user, Branches.Current) || pairTaken)
        {
            Console.WriteLine("That username already exists (use a different username or password).");
            Console.ReadKey();
            return;
        }

        accounts.Add(new string[] { user, pass, r == "1" ? "BManager" : "Staff", Branches.Current });
        SaveAccounts(accounts);

        Console.WriteLine("\nAccount added. It logs in directly to " + Branches.Current + ".");
        Console.ReadKey();
    }

    public List<string[]> LoadCustomers()
    {
        List<string[]> customers = new List<string[]>();
        if (!File.Exists("LaundryQueue.txt")) return customers;

        HashSet<string> removed = new HashSet<string>();
        if (File.Exists("RemovedCustomers.txt"))
        {
            foreach (string r in File.ReadAllLines("RemovedCustomers.txt"))
                if (r.Trim() != "") removed.Add(r.Trim().ToLower());
        }

        HashSet<string> seen = new HashSet<string>();
        string[] lines = File.ReadAllLines("LaundryQueue.txt");

        for (int i = 1; i < lines.Length; i++)
        {
            if (lines[i].Trim() == "") continue;
            string[] p = lines[i].Split('|');
            if (p.Length < 2) continue;

            string name = p[1].Trim();
            string key = name.ToLower();

            if (name == "Walk-in" || removed.Contains(key) || seen.Contains(key)) continue;

            seen.Add(key);
            customers.Add(new string[] { name, p[0] });
        }

        return customers;
    }

    Table BuildAccountsTable(List<string[]> accounts, string search)
    {
        var table = new Table();
        table.Border(TableBorder.Rounded);
        table.Title("Accounts - " + Branches.Current);
        table.AddColumn("Username");
        table.AddColumn("Password");
        table.AddColumn("Role");

        foreach (string[] row in accounts)
        {
            if (row[3] != Branches.Current) continue;    

            string roleLabel = row[2] == "BManager" ? "Branch Manager" : "Staff";
            if (!Search.Matches(row[0] + " " + roleLabel, search)) continue;
            table.AddRow(Markup.Escape(row[0]), Markup.Escape(row[1]), roleLabel);
        }

        foreach (string[] c in LoadCustomers())
        {
            if (!Search.Matches(c[0] + " Customer", search)) continue;
            table.AddRow(Markup.Escape(c[0]), c[1], "Customer");
        }

        return table;
    }

    public void SaveAccountsTable(List<string[]> accounts)
    {
        TableFile.Save("AccountsTable.txt", BuildAccountsTable(accounts, ""));
    }

    public void ViewAccounts()
    {
        string search = "";

        while (true)
        {
            AnsiConsole.Clear();

            Table table = BuildAccountsTable(LoadAccounts(), search);
            AnsiConsole.Write(table);

            if (table.Rows.Count == 0)
                AnsiConsole.MarkupLine("[grey]No match found.[/]");
            else
                AnsiConsole.MarkupLine("[green]" + table.Rows.Count + " result(s) found.[/]");

            search = Search.Ask("Search name or role (Branch Manager, Staff, Customer)");
            if (search == null) break;
        }
    }

    public void RemoveAccount()
    {
        AnsiConsole.Clear();

        List<string[]> accounts = LoadAccounts();

       
        List<string[]> visible = new List<string[]>();
        foreach (string[] a in accounts)
            if (a[3] == Branches.Current) visible.Add(a);

        List<string[]> customers = LoadCustomers();
        int total = visible.Count + customers.Count;

        if (total == 0)
        {
            Console.WriteLine("No accounts yet.");
            Console.ReadKey();
            return;
        }

        int n = 1;
        foreach (string[] a in visible)
        {
            Console.WriteLine("  [" + n + "] " + a[0] + " - " + (a[2] == "BManager" ? "Branch Manager" : "Staff"));
            n++;
        }
        foreach (string[] c in customers)
        {
            Console.WriteLine("  [" + n + "] " + c[0] + " - Customer");
            n++;
        }

        Console.Write("\nEnter the number to remove | Press Enter to go back: ");
        string input = (Console.ReadLine() ?? "").Trim();
        if (input == "") return;

        int pick;
        if (!int.TryParse(input, out pick) || pick < 1 || pick > total)
        {
            Console.WriteLine("Invalid number.");
            Console.ReadKey();
            return;
        }

        bool isCustomer = pick > visible.Count;
        string name = isCustomer ? customers[pick - visible.Count - 1][0] : visible[pick - 1][0];

        Console.WriteLine("\nRemoving: " + name);
        Console.Write("Are you sure? (Y/N): ");

        if ((Console.ReadLine() ?? "").ToUpper() == "Y")
        {
            if (isCustomer)
            {
                File.AppendAllText("RemovedCustomers.txt", name + Environment.NewLine);
                SaveAccountsTable(accounts);
            }
            else
            {
                accounts.Remove(visible[pick - 1]);
                SaveAccounts(accounts);
            }
            Console.WriteLine("\nAccount removed.");
        }
        else
        {
            Console.WriteLine("\nCancelled.");
        }

        Console.ReadKey();
    }

  
    public List<string[]> LoadAccounts()
    {
        List<string[]> accounts = new List<string[]>();
        bool seed = !File.Exists(AccountsFile());

        if (File.Exists(AccountsFile()))
        {
            foreach (string line in File.ReadAllLines(AccountsFile()))
            {
                if (line.Trim() == "") continue;
                string[] p = line.Split('|');
                if (p.Length < 3) continue;

                if (p.Length == 3)
                {
                    if (p[1] == "BManager123" || p[1] == "Worker123")
                    {
                        seed = true;
                        continue;
                    }

                    accounts.Add(new string[] { p[0], p[1], p[2], Branches.Names[0] });
                }
                else
                {
                    string br = Array.IndexOf(Branches.Names, p[3]) >= 0 ? p[3] : Branches.Names[0];
                    accounts.Add(new string[] { p[0], p[1], p[2], br });
                }
            }
        }

        if (accounts.Count == 0) seed = true;

       
        if (seed)
        {
            foreach (string br in Branches.Names)
            {
                string letter = br.Substring(0, 1);

                bool hasManager = false;
                bool hasStaff = false;

                foreach (string[] a in accounts)
                {
                    if (a[3] != br) continue;
                    if (a[1] == "BManager" + letter) hasManager = true;
                    if (a[1] == "Worker" + letter) hasStaff = true;
                }

                if (!hasManager) accounts.Add(new string[] { "BManager", "BManager" + letter, "BManager", br });
                if (!hasStaff) accounts.Add(new string[] { "Worker", "Worker" + letter, "Staff", br });
            }

            SaveAccounts(accounts);
        }

        return accounts;
    }

    public void SaveAccounts(List<string[]> accounts)
    {
        StreamWriter writer = new StreamWriter(AccountsFile());

        foreach (string[] row in accounts)
            writer.WriteLine(row[0] + "|" + row[1] + "|" + row[2] + "|" + row[3]);

        writer.Close();

        SaveAccountsTable(accounts);
    }

   
    public void ViewInventory()
    {
        string[] files;

        try
        {
            files = Directory.GetFiles(".", "Inventory_*.txt");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Could not read the inventory files: " + ex.Message);
            Console.ReadKey();
            return;
        }

        if (files.Length == 0)
        {
            AnsiConsole.Clear();
            Console.WriteLine("No inventory record yet. Use Check Inventory to fill it in.");
            Console.ReadKey();
            return;
        }

        Array.Sort(files);

        int day = 0, month = 0, year = 0;
        string label = "All records";

        while (true)
        {
            AnsiConsole.Clear();
            AnsiConsole.MarkupLine("[bold yellow]View Inventory - " + Markup.Escape(Branches.Current) + "[/]\n");
            AnsiConsole.MarkupLine("[bold yellow]Inventory - " + Markup.Escape(label) + "[/]\n");

            int shown = 0;

            foreach (string f in files)
            {
                string text = Path.GetFileNameWithoutExtension(f).Replace("Inventory_", "");
                DateTime d;

                if (!DateTime.TryParseExact(text, "yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out d))
                    continue;

                if (!DateSearch.Matches(d, day, month, year)) continue;

                try
                {
                    Console.WriteLine("==================== " + d.ToString("MMMM dd, yyyy") + " ====================");
                    Console.WriteLine(File.ReadAllText(f));
                    shown++;
                }
                catch (IOException ex)
                {
                    Console.WriteLine("Could not open " + Path.GetFileName(f) + ": " + ex.Message);
                }
            }

            if (shown == 0)
                AnsiConsole.MarkupLine("[grey]No inventory record found for " + Markup.Escape(label) + ".[/]");
            else
                AnsiConsole.MarkupLine("[green]" + shown + " result(s) found.[/]");

            Console.Write("\nSearch date | Press Enter to go back: ");
            string s = (Console.ReadLine() ?? "").Trim();
            if (s == "") break;

            try
            {
                DateSearch.Parse(s, out day, out month, out year);
                label = DateSearch.Label(day, month, year);
            }
            catch (FormatException)
            {
                Console.WriteLine("Invalid date. Try something like: 03/09/2025, March 9, 2025, March 2025 or 2025");
                Console.WriteLine("Press any key and try again.");
                Console.ReadKey();
            }
        }
    }

   

    static void AddBranchSale(SortedDictionary<string, double[]> sales, SortedDictionary<string, int[]> orders,
        string key, int branch, double cost)
    {
        if (!sales.ContainsKey(key))
        {
            sales[key] = new double[Branches.Names.Length];
            orders[key] = new int[Branches.Names.Length];
        }

        sales[key][branch] += cost;
        orders[key][branch]++;
    }

  
    static string PeriodLabel(string key)
    {
        System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
        DateTime d;

        if (key.Length == 10 && DateTime.TryParseExact(key, "yyyy-MM-dd", inv, System.Globalization.DateTimeStyles.None, out d))
            return d.ToString("MMMM dd, yyyy");
        if (key.Length == 7 && DateTime.TryParseExact(key, "yyyy-MM", inv, System.Globalization.DateTimeStyles.None, out d))
            return d.ToString("MMMM yyyy");
        return key;
    }

    static bool PeriodMatches(string key, int day, int month, int year)
    {
        int ky = int.Parse(key.Substring(0, 4));
        int km = key.Length >= 7 ? int.Parse(key.Substring(5, 2)) : 0;
        int kd = key.Length >= 10 ? int.Parse(key.Substring(8, 2)) : 0;

        if (year != 0 && ky != year) return false;
        if (month != 0 && km != 0 && km != month) return false;
        if (day != 0 && kd != 0 && kd != day) return false;
        return true;
    }

  
    static Table CompareTable(string title, SortedDictionary<string, double[]> sales, SortedDictionary<string, int[]> orders,
        int day, int month, int year)
    {
        int n = Branches.Names.Length;

        var table = new Table();
        table.Border(TableBorder.Rounded);
        table.Title("[bold yellow]" + title + "[/]");
        table.AddColumn("Period");
        foreach (string b in Branches.Names)
            table.AddColumn(b + " (Orders)");
        table.AddColumn("Total (Orders)");
        table.AddColumn("Top Branch");

        double[] branchTotal = new double[n];
        int[] branchOrders = new int[n];
        double grand = 0;
        int grandOrders = 0;

        foreach (var row in sales)
        {
            if (!PeriodMatches(row.Key, day, month, year)) continue;

            List<string> cells = new List<string>();
            cells.Add(PeriodLabel(row.Key));

            double total = 0;
            int totalOrders = 0;
            int top = -1;

            for (int b = 0; b < n; b++)
            {
                double s = row.Value[b];
                int o = orders[row.Key][b];

                cells.Add(o == 0 ? "[grey]-[/]" : "P" + s.ToString("N2") + " (" + o + ")");

                total += s;
                totalOrders += o;
                branchTotal[b] += s;
                branchOrders[b] += o;

                if (s > 0 && (top == -1 || s > row.Value[top])) top = b;
            }

            grand += total;
            grandOrders += totalOrders;

            cells.Add("[bold]P" + total.ToString("N2") + " (" + totalOrders + ")[/]");
            cells.Add(top == -1 ? "-" : "[green]" + Branches.Names[top] + "[/]");

            table.AddRow(cells.ToArray());
        }

        if (table.Rows.Count == 0)
        {
            table.Caption("[grey]No records found.[/]");
            return table;
        }

       
        List<string> last = new List<string>();
        last.Add("[bold]TOTAL[/]");

        int best = -1;
        for (int b = 0; b < n; b++)
        {
            last.Add("[bold]P" + branchTotal[b].ToString("N2") + " (" + branchOrders[b] + ")[/]");
            if (branchTotal[b] > 0 && (best == -1 || branchTotal[b] > branchTotal[best])) best = b;
        }

        last.Add("[bold green]P" + grand.ToString("N2") + " (" + grandOrders + ")[/]");
        last.Add(best == -1 ? "-" : "[bold green]" + Branches.Names[best] + "[/]");
        table.AddRow(last.ToArray());

        return table;
    }

   
    static void Combine(SortedDictionary<string, double[]> sales, SortedDictionary<string, int[]> orders,
        int day, int month, int year, SortedDictionary<string, double> money, SortedDictionary<string, int> count)
    {
        foreach (var row in sales)
        {
            if (!PeriodMatches(row.Key, day, month, year)) continue;

            double total = 0;
            int totalOrders = 0;

            for (int b = 0; b < Branches.Names.Length; b++)
            {
                total += row.Value[b];
                totalOrders += orders[row.Key][b];
            }

            money[row.Key] = total;
            count[row.Key] = totalOrders;
        }
    }

    
    void OverallCharts(SortedDictionary<string, double[]> daySales, SortedDictionary<string, int[]> dayOrders,
        SortedDictionary<string, double[]> monthSales, SortedDictionary<string, int[]> monthOrders,
        SortedDictionary<string, double[]> yearSales, SortedDictionary<string, int[]> yearOrders,
        int day, int month, int year)
    {
        int n = Branches.Names.Length;
        double[] branchTotal = new double[n];

        foreach (var row in daySales)
        {
            if (!PeriodMatches(row.Key, day, month, year)) continue;
            for (int b = 0; b < n; b++)
                branchTotal[b] += row.Value[b];
        }

        Spectre.Console.Color[] colors = { Spectre.Console.Color.Green, Spectre.Console.Color.Blue, Spectre.Console.Color.Yellow };

        var branchChart = new BarChart().Width(60).Label("[bold yellow]Sales per Branch (P)[/]").CenterLabel();
        for (int b = 0; b < n; b++)
            branchChart.AddItem(Branches.Names[b], Math.Round(branchTotal[b], 2), colors[b % colors.Length]);
        AnsiConsole.Write(branchChart);
        AnsiConsole.WriteLine();

        SortedDictionary<string, double> dMoney = new SortedDictionary<string, double>();
        SortedDictionary<string, int> dCount = new SortedDictionary<string, int>();
        Combine(daySales, dayOrders, day, month, year, dMoney, dCount);
        ShowPeriod("Overall Daily", dMoney, dCount, 14);

        SortedDictionary<string, double> mMoney = new SortedDictionary<string, double>();
        SortedDictionary<string, int> mCount = new SortedDictionary<string, int>();
        Combine(monthSales, monthOrders, 0, month, year, mMoney, mCount);
        ShowPeriod("Overall Monthly", mMoney, mCount, 0);

        SortedDictionary<string, double> yMoney = new SortedDictionary<string, double>();
        SortedDictionary<string, int> yCount = new SortedDictionary<string, int>();
        Combine(yearSales, yearOrders, 0, 0, year, yMoney, yCount);
        ShowPeriod("Overall Yearly", yMoney, yCount, 0);
    }

    public void OverallReport()
    {
        SortedDictionary<string, double[]> daySales = new SortedDictionary<string, double[]>();
        SortedDictionary<string, int[]> dayOrders = new SortedDictionary<string, int[]>();
        SortedDictionary<string, double[]> monthSales = new SortedDictionary<string, double[]>();
        SortedDictionary<string, int[]> monthOrders = new SortedDictionary<string, int[]>();
        SortedDictionary<string, double[]> yearSales = new SortedDictionary<string, double[]>();
        SortedDictionary<string, int[]> yearOrders = new SortedDictionary<string, int[]>();

        for (int b = 0; b < Branches.Names.Length; b++)
        {
            string file = Path.Combine(Branches.Root, Branches.Names[b], "LaundryQueue.txt");
            if (!File.Exists(file)) continue;

            string[] lines;

            try
            {
                lines = File.ReadAllLines(file);
            }
            catch (IOException ex)
            {
                Console.WriteLine("Could not read the sales of " + Branches.Names[b] + ": " + ex.Message);
                Console.ReadKey();
                continue;
            }

            foreach (string line in lines)
            {
                if (line.Trim() == "") continue;

                string[] p = line.Split('|');
                if (p.Length < 14 || p[9].Length < 10) continue;

                double cost;
                if (!double.TryParse(p[3], out cost)) continue;

                string date = SalesDate(p);

                AddBranchSale(daySales, dayOrders, date, b, cost);
                AddBranchSale(monthSales, monthOrders, date.Substring(0, 7), b, cost);
                AddBranchSale(yearSales, yearOrders, date.Substring(0, 4), b, cost);
            }
        }

        if (daySales.Count == 0)
        {
            AnsiConsole.Clear();
            Console.WriteLine("No sales yet in any branch.");
            Console.ReadKey();
            return;
        }

       
        try
        {
            TableFile.SaveMany(Path.Combine(Branches.Root, "OverallSalesReport.txt"), new List<Table>
            {
                CompareTable("Daily Sales per Branch", daySales, dayOrders, 0, 0, 0),
                CompareTable("Monthly Sales per Branch", monthSales, monthOrders, 0, 0, 0),
                CompareTable("Yearly Sales per Branch", yearSales, yearOrders, 0, 0, 0)
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine("Could not save the overall report file: " + ex.Message);
        }

        int day = 0, month = 0, year = 0;
        string label = "All records";

        while (true)
        {
            AnsiConsole.Clear();
            AnsiConsole.MarkupLine("[bold yellow]OVERALL SALES REPORT - ALL BRANCHES - " + Markup.Escape(label) + "[/]\n");

            Table daily = CompareTable("Daily Sales per Branch", daySales, dayOrders, day, month, year);
            daily.Expand();
            AnsiConsole.Write(daily);
            AnsiConsole.WriteLine();

            Table monthly = CompareTable("Monthly Sales per Branch", monthSales, monthOrders, 0, month, year);
            monthly.Expand();
            AnsiConsole.Write(monthly);
            AnsiConsole.WriteLine();

            Table yearly = CompareTable("Yearly Sales per Branch", yearSales, yearOrders, 0, 0, year);
            yearly.Expand();
            AnsiConsole.Write(yearly);
            AnsiConsole.WriteLine();

            OverallCharts(daySales, dayOrders, monthSales, monthOrders, yearSales, yearOrders, day, month, year);

            Console.Write("\nSearch date | Press Enter to go back: ");
            string s = (Console.ReadLine() ?? "").Trim();

            if (s == "") break;

            try
            {
                DateSearch.Parse(s, out day, out month, out year);
                label = DateSearch.Label(day, month, year);
            }
            catch (FormatException)
            {
                Console.WriteLine("Invalid date. Try something like: 03/09/2025, March 2025 or 2025");
                Console.WriteLine("Press any key and try again.");
                Console.ReadKey();
            }
        }
    }

    static void AddMoney(IDictionary<string, double> d, string key, double value)
    {
        if (d.ContainsKey(key)) d[key] += value;
        else d[key] = value;
    }

    static void AddCount(IDictionary<string, int> d, string key)
    {
        if (d.ContainsKey(key)) d[key]++;
        else d[key] = 1;
    }

    static string SalesDate(string[] p)
    {
        DateTime d;

        if (DateTime.TryParseExact(p[13].Trim(), "MMM dd, yyyy hh:mm tt",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out d))
            return d.ToString("yyyy-MM-dd");

        return p[9];
    }

   
    public void SalesReport()
    {
        BuildSales(true);
    }

   
    public void SaveSalesTables()
    {
        BuildSales(false);
    }

    void BuildSales(bool show)
    {
        if (show) AnsiConsole.Clear();

        if (!File.Exists("LaundryQueue.txt"))
        {
            if (show)
            {
                Console.WriteLine("No sales yet.");
                Console.ReadKey();
            }
            return;
        }

        List<string[]> rows = new List<string[]>();

        foreach (string line in File.ReadAllLines("LaundryQueue.txt"))
        {
            if (line.Trim() == "") continue;

            string[] p = line.Split('|');
            if (p.Length < 14 || p[9].Length < 10) continue;

            double c;
            if (!double.TryParse(p[3], out c)) continue;

            p[9] = SalesDate(p);
            rows.Add(p);
        }

        if (rows.Count == 0)
        {
            if (show)
            {
                Console.WriteLine("No sales yet.");
                Console.ReadKey();
            }
            return;
        }

        rows.Sort((a, b) =>
        {
            int result = string.Compare(a[9], b[9], StringComparison.Ordinal);
            if (result != 0) return result;
            int x, y;
            int.TryParse(a[0], out x);
            int.TryParse(b[0], out y);
            return x.CompareTo(y);
        });

        SortedDictionary<string, double> salesDay = new SortedDictionary<string, double>();
        SortedDictionary<string, int> ordersDay = new SortedDictionary<string, int>();
        SortedDictionary<string, double> salesMonth = new SortedDictionary<string, double>();
        SortedDictionary<string, int> ordersMonth = new SortedDictionary<string, int>();
        SortedDictionary<string, double> salesYear = new SortedDictionary<string, double>();
        SortedDictionary<string, int> ordersYear = new SortedDictionary<string, int>();

        List<Table> dayTables = new List<Table>();
        Table table = null;
        string currentDay = "";
        double dayTotal = 0;
        int dayOrders = 0;
        double grand = 0;

        foreach (string[] p in rows)
        {
            if (p[9] != currentDay)
            {
                if (table != null) FinishDay(table, dayOrders, dayTotal, dayTables);

                currentDay = p[9];
                dayTotal = 0;
                dayOrders = 0;
                table = NewDayTable(currentDay);
            }

            double cost = double.Parse(p[3]);
            dayTotal += cost;
            dayOrders++;
            grand += cost;

            AddMoney(salesDay, p[9], cost);
            AddCount(ordersDay, p[9]);
            AddMoney(salesMonth, p[9].Substring(0, 7), cost);
            AddCount(ordersMonth, p[9].Substring(0, 7));
            AddMoney(salesYear, p[9].Substring(0, 4), cost);
            AddCount(ordersYear, p[9].Substring(0, 4));

            table.AddRow(p[10], Markup.Escape(p[1]), Markup.Escape(p[11]), p[2], Markup.Escape(p[7]),
                p[12] + "kg", p[0], Markup.Escape(p[8]), Markup.Escape(p[6]), Markup.Escape(p[13]),
                "P" + p[3], Markup.Escape(p[4]), Markup.Escape(p[5]));
        }

        FinishDay(table, dayOrders, dayTotal, dayTables);

        TableFile.SaveMany("SalesReportTable.txt", dayTables);

        var summary = new Table();
        summary.Border(TableBorder.Rounded);
        summary.Title("Sales Summary");
        summary.AddColumn("Type");
        summary.AddColumn("Period");
        summary.AddColumn("Orders");
        summary.AddColumn("Total Sales");
        AddSummaryRows(summary, "Daily", salesDay, ordersDay);
        AddSummaryRows(summary, "Monthly", salesMonth, ordersMonth);
        AddSummaryRows(summary, "Yearly", salesYear, ordersYear);
        summary.AddRow("OVERALL", "", rows.Count.ToString(), "P" + grand.ToString("f2"));
        TableFile.Save("SalesSummaryTable.txt", summary);

        if (!show) return;

        foreach (Table t in dayTables)
        {
            t.Expand();
            AnsiConsole.Write(t);
            AnsiConsole.WriteLine();
        }

        AnsiConsole.MarkupLine("[bold green]OVERALL TOTAL PROFIT: P" + grand.ToString("f2") + "[/]\n");

        ShowPeriod("Daily", salesDay, ordersDay, 0);
        ShowPeriod("Monthly", salesMonth, ordersMonth, 0);
        ShowPeriod("Yearly", salesYear, ordersYear, 0);

        Console.WriteLine("Press any key to go back...");
        Console.ReadKey();
    }

    Table NewDayTable(string day)
    {
        DateTime d;
        string title = DateTime.TryParse(day, out d) ? d.ToString("MMMM dd, yyyy") : day;

        var table = new Table();
        table.Border(TableBorder.Rounded);
        table.Title("[bold yellow]" + title + "[/]");

        table.AddColumn("CustomerID");
        table.AddColumn("Name");
        table.AddColumn("Contact Number");
        table.AddColumn("MachineID");
        table.AddColumn("Itemtype");
        table.AddColumn("Load");
        table.AddColumn("OrderID");
        table.AddColumn("Service Type");
        table.AddColumn("Option");
        table.AddColumn("Pick-up Schedule");
        table.AddColumn("Total Cost");
        table.AddColumn("Payment Status");
        table.AddColumn("Order Status");

        return table;
    }

    void FinishDay(Table table, int orders, double total, List<Table> list)
    {
        table.AddRow("", "", "", "", "", "", "", "", "",
            "[bold]TOTAL PROFIT:[/]", "[bold green]P" + total.ToString("f2") + "[/]",
            "", "[bold]" + orders + " orders[/]");
        list.Add(table);
    }

    void AddSummaryRows(Table t, string type, SortedDictionary<string, double> sales, SortedDictionary<string, int> orders)
    {
        foreach (var d in sales)
            t.AddRow(type, d.Key, orders[d.Key].ToString(), "P" + d.Value.ToString("f2"));
    }

    
    void ShowPeriod(string name, SortedDictionary<string, double> sales, SortedDictionary<string, int> orders, int maxPoints)
    {
        if (sales.Count == 0) return;

        var chart = new BarChart().Width(60).Label("[bold yellow]" + name + " Sales (P)[/]").CenterLabel();
        foreach (var d in sales)
            chart.AddItem(d.Key, Math.Round(d.Value, 2), Spectre.Console.Color.Green);
        AnsiConsole.Write(chart);
        AnsiConsole.WriteLine();

        if (maxPoints > 0 && orders.Count > maxPoints)
        {
            AnsiConsole.MarkupLine("[grey]" + name + " Frequency Polygon: search a month or a date to see it.[/]\n");
            return;
        }

        DrawPolygon(name + " Frequency Polygon (Number of Orders)", orders);
    }

    void DrawPolygon(string title, SortedDictionary<string, int> data)
    {
        if (data.Count == 0) return;

        AnsiConsole.MarkupLine("[bold yellow]" + title + "[/]\n");

        List<string> keys = new List<string>(data.Keys);
        List<int> vals = new List<int>(data.Values);

        int max = 0;
        foreach (int v in vals)
            if (v > max) max = v;

        int step = keys[0].Length + 2;

        for (int row = max; row >= 0; row--)
        {
            Console.Write(row.ToString().PadLeft(3) + " │");

            for (int i = 0; i < keys.Count; i++)
            {
                if (vals[i] == row)
                {
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.Write("●".PadRight(step));
                    Console.ResetColor();
                }
                else
                {
                    Console.Write(new string(' ', step));
                }
            }

            Console.WriteLine();
        }

        Console.WriteLine("    └" + new string('─', keys.Count * step));

        Console.Write("     ");
        foreach (string k in keys)
            Console.Write(k.PadRight(step));

        Console.WriteLine("\n");
    }
}

class BranchManagerMenu
{
    public void BMenuScreeen()
    {
        while (true)
        {
            AnsiConsole.Clear();
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("              Welcome LaundryMate!            ");
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("  Branch: " + Branches.Current);
            Console.WriteLine("\n  [1] Manage Staff");
            Console.WriteLine("  [2] Check Inventory");
            Console.WriteLine("  [3] View Inventory");
            Console.WriteLine("  [4] Unclaimed Laundry");
            Console.WriteLine("  [5] Log Out");

            Console.Write("\nEnter your choice: ");
            string num = Console.ReadLine();

            if (num == "1") ManageStaff();
            else if (num == "2") Checking();
            else if (num == "3") new AdminMenu().ViewInventory();
            else if (num == "4") UnclaimedMenu();
            else if (num == "5") break;
            else
            {
                Console.WriteLine("Invalid choice.");
                Console.WriteLine("Press any key and try again.");
                Console.ReadKey();
            }
        }
    }

  

    public void UnclaimedMenu()
    {
        while (true)
        {
            AnsiConsole.Clear();
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("        Unclaimed Laundry - " + Branches.Current);
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("\n  [1] View Holding Area");
            Console.WriteLine("  [2] Mark as Claimed");
            Console.WriteLine("  [3] Send Reminder");
            Console.WriteLine("  [4] View Logbook");
            Console.WriteLine("  [5] Back");

            Console.Write("\nEnter your choice: ");
            string num = Console.ReadLine();

            if (num == "1") ViewHolding();
            else if (num == "2") ClaimLaundry();
            else if (num == "3") SendReminder();
            else if (num == "4") ViewLogbook();
            else if (num == "5") break;
            else
            {
                Console.WriteLine("Invalid choice.");
                Console.ReadKey();
            }
        }
    }

   
    public void ShowHolding(string search, int from, int to)
    {
        AnsiConsole.MarkupLine("[bold cyan]Branch: " + Markup.Escape(Branches.Current) + "[/]\n");

        List<Table> tables = Holding.BuildTables(search);

        for (int i = from; i <= to; i++)
        {
            AnsiConsole.Write(tables[i]);
            AnsiConsole.WriteLine();
        }

        if (to < 3)
        {
            AnsiConsole.MarkupLine("[grey]Keep each order sealed in a plastic bag with the customer's name, contact number, drop-off date and order ID on the outside.[/]");
            AnsiConsole.MarkupLine("[grey]Shelf: 0-" + (Holding.PickupWindowDays - 1) + " days overdue | Rack: " + Holding.PickupWindowDays + "-" + (Holding.BackRoomDays - 1) +
                " days | Back-Room: " + Holding.BackRoomDays + "-" + (Holding.RetentionDays - 1) + " days.[/]");
        }
    }

    public void ViewHolding()
    {
        string search = "";

        while (true)
        {
            AnsiConsole.Clear();
            Holding.AutoMessages();
            Holding.SaveTable();
            ShowHolding(search, 0, 2);

            search = Search.Ask();
            if (search == null) break;
        }
    }

    public string[] PickHeld(string idPrompt, int from, int to)
    {
        while (true)
        {
            AnsiConsole.Clear();
            Holding.AutoMessages();
            Holding.SaveTable();
            ShowHolding("", from, to);

            string search = Search.Ask();
            if (search == null) return null;

            while (true)
            {
                AnsiConsole.Clear();
                ShowHolding(search, from, to);

                Console.Write("\n" + idPrompt + " | Press Enter to search again: ");
                string id = (Console.ReadLine() ?? "").Trim();
                if (id == "") break;

                string[] p = Holding.Find(id);
                int stage = p == null ? -1 : Holding.StageOf(p);

                if (p == null || stage < from || stage > to || !Search.Matches(p[1], search))
                {
                    Console.WriteLine("That order ID is not in the results above.");
                    Console.ReadKey();
                    continue;
                }

                return p;
            }
        }
    }

    public void ClaimLaundry()
    {
        string[] p = PickHeld("Enter Order ID picked up", 0, 2);
        if (p == null) return;

        Holding.Write(p[0], p[1], "Claimed");
        Holding.SaveTable();

        bool ok = Notice.Send(p[1], p[0], "CLAIMED:ORDER PICKED UP~Order ID: " + p[0] +
            "~Your laundry was picked up. Thank you for choosing LaundryMate!");

        Console.WriteLine("\nOrder " + p[0] + " of " + p[1] + " was claimed and removed from the holding area.");
        Console.WriteLine(ok ? "The customer was notified (message saved in the customer's account)." : "WARNING: the customer message could not be saved.");
        Console.ReadKey();
    }

   
    public void MarkUnclaimed()
    {
        string[] p = PickHeld("Enter Order ID not picked up", 0, 2);
        if (p == null) return;

        if (Holding.HasAction(p[0], "Unclaimed") || Holding.DaysOver(p) >= Holding.PickupWindowDays)
        {
            Console.WriteLine("This order is already unclaimed.");
            Console.ReadKey();
            return;
        }

        Holding.Write(p[0], p[1], "Unclaimed");

        bool ok = true;
        if (!Holding.HasAction(p[0], "Unclaimed Notice")) ok = Holding.SendNotice(p, false);

        Holding.SaveTable();
        Console.WriteLine("\nOrder " + p[0] + " of " + p[1] + " is now unclaimed. The Branch Manager can see it in the holding area.");
        Console.WriteLine(ok ? "The customer was notified (message saved in the customer's account)." : "WARNING: the customer message could not be saved.");
        Console.ReadKey();
    }

    public void SendReminder()
    {
        string[] p = PickHeld("Enter Order ID to remind", 0, 2);
        if (p == null) return;

        int days = Holding.DaysOver(p);
        bool final = Holding.IsFinalReminderTime(p);
        DateTime until = Holding.RetentionDate(p);

        List<string> lines = new List<string>();

        if (final)
        {
            lines.Add("FINAL REMINDER");
            lines.Add("Order ID: " + p[0]);
            lines.Add("Your laundry has not been picked up. This is your final notice.");
            lines.Add("It will be donated or disposed on " + until.ToString("MMMM dd, yyyy") + ". Please pick it up before then.");
        }
        else
        {
            lines.Add("PICK-UP REMINDER");
            lines.Add("Order ID: " + p[0]);
            lines.Add("Your laundry is ready and waiting for pick-up (" + days + " day(s) after the schedule).");
            lines.Add("Please pick it up before " + until.ToString("MMMM dd, yyyy") + ". Thank you for choosing LaundryMate!");
        }

        bool ok = Notice.Send(p[1], p[0], "REMINDER:" + string.Join("~", lines));

        if (!ok)
        {
            Console.WriteLine("\nWARNING: the reminder could not be saved in the customer's account. Nothing was logged.");
            Console.ReadKey();
            return;
        }

        Holding.Write(p[0], p[1], final ? "Final Reminder" : "Reminder");
        Holding.SaveTable();

        Console.WriteLine("\n" + (final ? "Final reminder" : "Reminder") + " sent to " + p[1] + "'s account (saved and checked).");
        Console.WriteLine("You can also call or text: " + p[11]);
        Console.ReadKey();
    }

  
    public bool DisposeLaundry()
    {
        string[] p = PickHeld("Enter Order ID to donate or dispose", 3, 3);
        if (p == null) return false;

        if (!Holding.HasFinalReminder(p[0]))
        {
            Console.WriteLine("\nThe final message was not sent to the customer yet.");
            Console.ReadKey();
            return true;
        }

        Console.Write("\nDonate or dispose Order " + p[0] + " of " + p[1] + "? (Y/N): ");

        if ((Console.ReadLine() ?? "").Trim().ToUpper() == "Y")
        {
            Holding.Write(p[0], p[1], "Donated / Disposed");
            Holding.SaveTable();
            Console.WriteLine("\nOrder " + p[0] + " was removed from the holding area and logged.");
        }
        else
        {
            Console.WriteLine("\nCancelled.");
        }

        Console.ReadKey();
        return true;
    }

    public void ViewLogbook()
    {
        AnsiConsole.Clear();

        var table = new Table();
        table.Border(TableBorder.Rounded);
        table.Title("Unclaimed Laundry Logbook - " + Markup.Escape(Branches.Current));
        table.AddColumn("Date");
        table.AddColumn("Order ID");
        table.AddColumn("Customer");
        table.AddColumn("Action");

        int count = 0;

        foreach (string[] r in Holding.ReadLog())
        {
            if (r[3] == "Baseline") continue;
            table.AddRow(r[0], r[1], Markup.Escape(r[2]), Markup.Escape(r[3]));
            count++;
        }

        if (count == 0) table.Caption("[grey]No record yet.[/]");

        AnsiConsole.Write(table);

        Console.Write("\nPress Enter to go back: ");
        Console.ReadLine();
    }

    public void Checking()
    {
        AnsiConsole.Clear();

        DateTime date = DateTime.Now;

        Console.WriteLine("\nCHECKING SUPPLIES | Press Enter to go back");

        int detergent = Input.ReadIntBack("Enter quantity of Detergent: ");
        if (detergent == -1) return;
        int fabcon = Input.ReadIntBack("Enter quantity of Fabric Conditioner: ");
        if (fabcon == -1) return;
        int bags = Input.ReadIntBack("Enter quantity of Plastic Bag: ");
        if (bags == -1) return;
        int hangers = Input.ReadIntBack("Enter quantity of Hangers: ");
        if (hangers == -1) return;
        int bleach = Input.ReadIntBack("Enter quantity of Bleach: ");
        if (bleach == -1) return;

        Console.WriteLine("\nCHECKING FIXED ASSETS | Press Enter to go back");
        Console.Write("Enter Status of Washing Machine: ");
        string statusMachine = (Console.ReadLine() ?? "").Trim();
        if (statusMachine == "") return;
        Console.Write("Enter Status of Iron: ");
        string statusIron = (Console.ReadLine() ?? "").Trim();
        if (statusIron == "") return;
        Console.Write("Enter Status of Weighing Scale: ");
        string statusScale = (Console.ReadLine() ?? "").Trim();
        if (statusScale == "") return;
        Console.Write("Enter Status of Basket: ");
        string statusBasket = (Console.ReadLine() ?? "").Trim();
        if (statusBasket == "") return;

        var supplies = new Table();
        supplies.Border(TableBorder.Rounded);
        supplies.Title("Supplies");
        supplies.AddColumn("Item");
        supplies.AddColumn("Unit");
        supplies.AddColumn("Required");
        supplies.AddColumn("On Hand");
        supplies.AddColumn("Needed");
        supplies.AddRow("Detergent", "kg", "10", detergent.ToString(), Math.Max(0, 10 - detergent).ToString());
        supplies.AddRow("Fabric Conditioner", "bottle", "10", fabcon.ToString(), Math.Max(0, 10 - fabcon).ToString());
        supplies.AddRow("Plastic Bag", "roll", "10", bags.ToString(), Math.Max(0, 10 - bags).ToString());
        supplies.AddRow("Hangers", "piece", "50", hangers.ToString(), Math.Max(0, 50 - hangers).ToString());
        supplies.AddRow("Bleach", "bottle", "10", bleach.ToString(), Math.Max(0, 10 - bleach).ToString());

        var assets = new Table();
        assets.Border(TableBorder.Rounded);
        assets.Title("Fixed Assets");
        assets.AddColumn("Asset");
        assets.AddColumn("Status");
        assets.AddRow("Washing Machine", Markup.Escape(statusMachine));
        assets.AddRow("Iron", Markup.Escape(statusIron));
        assets.AddRow("Weighing Scale", Markup.Escape(statusScale));
        assets.AddRow("Basket", Markup.Escape(statusBasket));

        AnsiConsole.Write(supplies);
        AnsiConsole.WriteLine();
        AnsiConsole.Write(assets);

        StreamWriter writer = new StreamWriter("Inventory_" + date.ToString("yyyy-MM-dd") + ".txt");
        IAnsiConsole fileConsole = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.No,
            ColorSystem = ColorSystemSupport.NoColors,
            Out = new AnsiConsoleOutput(writer)
        });
        fileConsole.Profile.Width = 100;
        fileConsole.Write(supplies);
        fileConsole.WriteLine();
        fileConsole.Write(assets);
        writer.Close();

        Console.WriteLine("\n\nInventory saved.");
        Console.WriteLine("Press any key to go back...");
        Console.ReadKey();
    }

    public void ManageStaff()
    {
        while (true)
        {
            AnsiConsole.Clear();
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("               Manage Staff                   ");
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("\n  [1] Add Staff");
            Console.WriteLine("  [2] View Staff");
            Console.WriteLine("  [3] Remove Staff");
            Console.WriteLine("  [4] Mark Attendance");
            Console.WriteLine("  [5] View Attendance");
            Console.WriteLine("  [6] Back");

            Console.Write("\nEnter your choice: ");
            string num = Console.ReadLine();

            if (num == "1") AddStaff();
            else if (num == "2") ViewStaff();
            else if (num == "3") RemoveStaff();
            else if (num == "4") MarkAttendance();
            else if (num == "5") AttendanceReport.Show(LoadAttendance());
            else if (num == "6") break;
            else
            {
                Console.WriteLine("Invalid choice.");
                Console.ReadKey();
            }
        }
    }

    public void MarkAttendance()
    {
        AnsiConsole.Clear();

        List<string[]> staff = LoadStaff();

        if (staff.Count == 0)
        {
            Console.WriteLine("No staff records yet. Add staff first.");
            Console.ReadKey();
            return;
        }

        DateTime date = DateTime.Now;

        string day = date.ToString("yyyy-MM-dd");

        Console.WriteLine("\nATTENDANCE FOR " + date.ToString("MMMM dd, yyyy") + " | Press Enter to go back\n");

        List<string[]> all = LoadAttendance();
        all.RemoveAll(r => r[0] == day);

        foreach (string[] s in staff)
        {
            string answer = "";

            while (answer != "Y" && answer != "N")
            {
                Console.Write(s[0] + " - Present? (Y/N): ");
                answer = (Console.ReadLine() ?? "").Trim().ToUpper();

                if (answer == "")
                {
                    Console.WriteLine("\nCancelled. Nothing was saved.");
                    Console.ReadKey();
                    return;
                }
            }

            all.Add(new string[] { day, s[0], answer == "Y" ? "Present" : "Absent" });
        }

        SaveAttendance(all);

        int present = 0;
        foreach (string[] r in all)
            if (r[0] == day && r[2] == "Present") present++;

        Console.WriteLine("\nAttendance saved.");
        Console.WriteLine("Present on " + date.ToString("MMMM dd, yyyy") + ": " + present + " of " + staff.Count);
        Console.WriteLine("\nPress any key to go back...");
        Console.ReadKey();
    }

    public void AddStaff()
    {
        AnsiConsole.Clear();

        Console.Write("Enter Staff Name | Press Enter to go back: ");
        string name = Console.ReadLine().Trim().Replace("|", " ");
        if (name == "") return;

        Console.Write("Enter Position | Press Enter to go back: ");
        string position = Console.ReadLine().Trim().Replace("|", " ");
        if (position == "") return;

        List<string[]> staff = LoadStaff();
        staff.Add(new string[] { name, position });
        SaveStaff(staff);

        Console.WriteLine("\nStaff added.");
        Console.ReadKey();
    }

    public void ViewStaff()
    {
        AnsiConsole.Clear();

        List<string[]> staff = LoadStaff();

        if (staff.Count == 0)
        {
            Console.WriteLine("No staff records yet.");
            Console.ReadKey();
            return;
        }

        string today = DateTime.Now.ToString("yyyy-MM-dd");
        List<string[]> attendance = LoadAttendance();
        string search = "";

        while (true)
        {
            AnsiConsole.Clear();

            var table = new Table();
            table.Border(TableBorder.Rounded);
            table.Title("Staff");
            table.AddColumn("Name");
            table.AddColumn("Position");
            table.AddColumn("Attendance Today");

            foreach (string[] row in staff)
            {
                if (!Search.Matches(row[0], search)) continue;

                string status = "[grey]Not marked[/]";

                foreach (string[] a in attendance)
                {
                    if (a[0] == today && a[1] == row[0])
                        status = a[2] == "Present" ? "[green]Present[/]" : "[red]Absent[/]";
                }

                table.AddRow(Markup.Escape(row[0]), Markup.Escape(row[1]), status);
            }

            AnsiConsole.Write(table);

            if (table.Rows.Count == 0)
                AnsiConsole.MarkupLine("[grey]No match found.[/]");

            search = Search.Ask();
            if (search == null) break;
        }
    }

    public void RemoveStaff()
    {
        AnsiConsole.Clear();

        List<string[]> staff = LoadStaff();

        if (staff.Count == 0)
        {
            Console.WriteLine("No staff records yet.");
            Console.ReadKey();
            return;
        }

        for (int i = 0; i < staff.Count; i++)
            Console.WriteLine("  [" + (i + 1) + "] " + staff[i][0] + " - " + staff[i][1]);

        Console.Write("\nEnter the number to remove | Press Enter to go back: ");
        string input = (Console.ReadLine() ?? "").Trim();
        if (input == "") return;

        int pick;
        if (!int.TryParse(input, out pick) || pick < 1 || pick > staff.Count)
        {
            Console.WriteLine("Invalid number.");
            Console.ReadKey();
            return;
        }

        Console.WriteLine("\nRemoving: " + staff[pick - 1][0]);
        Console.Write("Are you sure? (Y/N): ");

        if (Console.ReadLine().ToUpper() == "Y")
        {
            staff.RemoveAt(pick - 1);
            SaveStaff(staff);
            Console.WriteLine("\nStaff removed.");
        }
        else
        {
            Console.WriteLine("\nCancelled.");
        }

        Console.ReadKey();
    }

    public List<string[]> LoadStaff()
    {
        List<string[]> staff = new List<string[]>();

        if (File.Exists("Staff.txt"))
        {
            foreach (string line in File.ReadAllLines("Staff.txt"))
            {
                if (line.Trim() == "") continue;

                string[] p = line.Split('|');
                if (p.Length < 2) continue;

                staff.Add(new string[] { p[0], p[1] });
            }
        }

        return staff;
    }

    public void SaveStaff(List<string[]> staff)
    {
        StreamWriter writer = new StreamWriter("Staff.txt");

        foreach (string[] row in staff)
            writer.WriteLine(row[0] + "|" + row[1]);

        writer.Close();

        var table = new Table();
        table.Border(TableBorder.Rounded);
        table.Title("Staff");
        table.AddColumn("Name");
        table.AddColumn("Position");

        foreach (string[] row in staff)
            table.AddRow(Markup.Escape(row[0]), Markup.Escape(row[1]));

        TableFile.Save("StaffTable.txt", table);
    }

    public List<string[]> LoadAttendance()
    {
        List<string[]> list = new List<string[]>();

        if (File.Exists("Attendance.txt"))
        {
            foreach (string line in File.ReadAllLines("Attendance.txt"))
            {
                if (line.Trim() == "") continue;

                string[] p = line.Split('|');
                if (p.Length < 3) continue;

                list.Add(p);
            }
        }

        return list;
    }

    public void SaveAttendance(List<string[]> all)
    {
        StreamWriter writer = new StreamWriter("Attendance.txt");

        foreach (string[] row in all)
            writer.WriteLine(row[0] + "|" + row[1] + "|" + row[2]);

        writer.Close();

        List<string[]> sorted = new List<string[]>(all);
        sorted.Sort((a, b) =>
        {
            int c = string.Compare(a[0], b[0], StringComparison.Ordinal);
            return c != 0 ? c : string.Compare(a[1], b[1], StringComparison.Ordinal);
        });

        var table = new Table();
        table.Border(TableBorder.Rounded);
        table.Title("Attendance");
        table.AddColumn("Date");
        table.AddColumn("Name");
        table.AddColumn("Status");

        foreach (string[] row in sorted)
            table.AddRow(row[0], Markup.Escape(row[1]), row[2]);

        TableFile.Save("AttendanceTable.txt", table);
    }
}

class Customer
{
    public int CustomerID { get; set; }
    public string Name { get; set; }
    public string ContactNumber { get; set; }

    public Customer(int cusID, string n, string contact)
    {
        CustomerID = cusID;
        Name = n;
        ContactNumber = contact;
    }
}

class LaundryOrder
{
    const double OnsiteStandard = 30;
    const double OnsiteBedLinens = 40;
    const double OnsiteHeavyCurtain = 45;

    const double DropStandard = 40;
    const double DropBedLinens = 50;
    const double DropHeavyCurtain = 55;
    const double Ironing = 65;

    
    public const double RushFee = 100;

    public Customer Customer { get; set; }
    public int MachineID { get; set; }
    public string Option { get; set; }
    public string PaymentStatus { get; set; }
    public string OrderStatus { get; set; }
    public int OrderID { get; set; }
    public string ServiceType { get; set; }
    public string ItemType { get; set; }
    public double LaundryLoad { get; set; }
    public DateTime PickUpSchedule { get; set; }
    public double TotalCost { get; set; }
    public bool DropIroning { get; set; }
    public bool Rush { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.Now;

    public LaundryOrder(int orID, string service, string item, double load, DateTime pick, bool ironing)
    {
        OrderID = orID;
        ServiceType = service;
        ItemType = item;
        LaundryLoad = load;
        PickUpSchedule = pick;
        DropIroning = ironing;
    }

    public double CalculateCost()
    {
        double rate;

        if (ServiceType == "Onsite")
        {
            if (ItemType == "Standard") rate = OnsiteStandard;
            else if (ItemType == "BedLinen") rate = OnsiteBedLinens;
            else rate = OnsiteHeavyCurtain;
        }
        else
        {
            if (ItemType == "Standard") rate = DropIroning ? Ironing : DropStandard;
            else if (ItemType == "BedLinen") rate = DropBedLinens;
            else rate = DropHeavyCurtain;
        }

        TotalCost = LaundryLoad * rate;

        if (Rush && ServiceType != "Onsite")
            TotalCost += RushFee;

        return TotalCost;
    }
}

class WashingMachine
{
    public int machineID;
    public const double capacity = 20;
    public string status;

    public WashingMachine(int mID)
    {
        machineID = mID;
        status = "Vacant";
    }

    public static WashingMachine m1 = new WashingMachine(1);
    public static WashingMachine m2 = new WashingMachine(2);
    public static WashingMachine m3 = new WashingMachine(3);
    public static WashingMachine m4 = new WashingMachine(4);
    public static WashingMachine m5 = new WashingMachine(5);
    public static WashingMachine m6 = new WashingMachine(6);

    public static WashingMachine[] All()
    {
        return new WashingMachine[] { m1, m2, m3, m4, m5, m6 };
    }

    public bool CheckAvailability()
    {
        return status == "Vacant";
    }

    public void UpdateMachineStatus()
    {
        status = "In Use";
        SaveMachine();
    }

    public static void LoadMachine()
    {
        foreach (WashingMachine machine in All())
            machine.status = "Vacant";

        if (!File.Exists("WashingMachine.txt"))
            return;

        foreach (string line in File.ReadAllLines("WashingMachine.txt"))
        {
            if (line.Trim() == "") continue;

            string[] data = line.Split(',');
            int id;

            if (data.Length < 2 || !int.TryParse(data[0], out id) || id < 1 || id > 6)
                continue;

            All()[id - 1].status = data[1].Trim();
        }
    }

    static Table BuildTable()
    {
        var table = new Table();
        table.Border(TableBorder.Rounded);
        table.Title("[bold yellow]Washing Machine[/]");

        table.AddColumn("MachineID");
        table.AddColumn("Capacity");
        table.AddColumn("Status");

        foreach (WashingMachine machine in All())
        {
            string statusText = machine.CheckAvailability() ? "[green]Vacant[/]" : "[red]In Use[/]";
            table.AddRow(machine.machineID.ToString(), capacity + "kg", statusText);
        }

        return table;
    }

    public static void DisplayTable()
    {
        AnsiConsole.Write(BuildTable());
        AnsiConsole.WriteLine();
    }

    public static void SaveMachine()
    {
        StreamWriter writer = new StreamWriter("WashingMachine.txt");

        foreach (WashingMachine machine in All())
            writer.WriteLine(machine.machineID + "," + machine.status);

        writer.Close();

        TableFile.Save("WashingMachineTable.txt", BuildTable());
    }
}

class Payment
{
    public double AmountDue { get; set; }
    public double AmountPaid { get; set; }
    public double Change { get; set; }
    public string PaymentStatus { get; set; }

    public void ProcessPayment(double TotalCost)
    {
        AmountDue = TotalCost;

        Console.WriteLine("\n----------------------------------------------------------");
        Console.WriteLine("Amount Due: " + AmountDue.ToString("f2"));

        while (true)
        {
            Console.Write("\nEnter Amount Paid: ");
            double paid;

            if (!double.TryParse(Console.ReadLine(), out paid))
            {
                Console.WriteLine("Invalid amount. Please enter a number.");
                continue;
            }

            if (paid >= AmountDue)
            {
                AmountPaid = paid;
                Change = AmountPaid - AmountDue;
                PaymentStatus = "Payment Complete.";
                break;
            }

            Console.WriteLine("Amount is not enough. Please enter at least " + AmountDue.ToString("f2") + ".");
        }
    }
}

class OrderStatus
{
    public int OrderID;
    public string Status;

    public OrderStatus(int id)
    {
        OrderID = id;
        Status = "Pending";
    }
}

class QueueManager
{
    public static void AddQueue(LaundryOrder order)
    {
        bool newFile = !File.Exists("LaundryQueue.txt");
        StreamWriter writer = new StreamWriter("LaundryQueue.txt", true);

        if (newFile)
            writer.WriteLine("OrderID|Customer|MachineID|TotalCost|PaymentStatus|OrderStatus|Option|ItemType|ServiceType|Date|CustomerID|Contact|Load|Pickup");

        string pickup = order.ServiceType == "Onsite"
            ? "-"
            : order.PickUpSchedule.ToString("MMM dd, yyyy hh:mm tt");

        writer.WriteLine(
            order.OrderID + "|" +
            order.Customer.Name + "|" +
            order.MachineID + "|" +
            order.TotalCost.ToString("f2") + "|" +
            order.PaymentStatus + "|" +
            order.OrderStatus + "|" +
            order.Option + "|" +
            order.ItemType + "|" +
            order.ServiceType + "|" +
            order.OrderDate.ToString("yyyy-MM-dd") + "|" +
            order.Customer.CustomerID + "|" +
            order.Customer.ContactNumber + "|" +
            order.LaundryLoad + "|" +
            pickup
        );

        writer.Close();

        SaveQueueTable();

        AdminMenu admin = new AdminMenu();
        admin.SaveAccountsTable(admin.LoadAccounts());
        admin.SaveSalesTables();
    }

   
    static Table BuildTable(string search)
    {
        var table = new Table();
        table.Border(TableBorder.Rounded);

        if (search == "")
            table.Title("[bold yellow]LaundryQueue[/]");
        else
            table.Title("[bold yellow]LaundryQueue - search: " + Markup.Escape(search) + "[/]");

        table.AddColumn("CustomerID");
        table.AddColumn("Name");
        table.AddColumn("Contact Number");
        table.AddColumn("MachineID");
        table.AddColumn("Itemtype");
        table.AddColumn("Load");
        table.AddColumn("OrderID");
        table.AddColumn("Service Type");
        table.AddColumn("Option");
        table.AddColumn("Pick-up Schedule");
        table.AddColumn("Total Cost");
        table.AddColumn("Payment Status");
        table.AddColumn("Order Status");

        if (!File.Exists("LaundryQueue.txt")) return table;

        string[] lines = File.ReadAllLines("LaundryQueue.txt");

        for (int i = 1; i < lines.Length; i++)
        {
            if (lines[i].Trim() == "") continue;

            string[] p = lines[i].Split('|');
            if (p.Length < 14) continue;

            if (!Search.Matches(p[1], search)) continue;

            table.AddRow(p[10], Markup.Escape(p[1]), Markup.Escape(p[11]), p[2],
                Markup.Escape(p[7]), p[12] + "kg", p[0], Markup.Escape(p[8]),
                Markup.Escape(p[6]), Markup.Escape(p[13]), "P" + p[3],
                Markup.Escape(p[4]), Markup.Escape(p[5]));
        }

        return table;
    }

    public static void DisplayQueue(string search)
    {
        Table table = BuildTable(search);
        table.Expand();
        AnsiConsole.Write(table);

        if (table.Rows.Count == 0)
            AnsiConsole.MarkupLine("[grey]No customer found.[/]");
    }

   
    public static void SaveQueueTable()
    {
        TableFile.Save("LaundryQueueTable.txt", BuildTable(""));
    }
}

class StaffMenu
{
    public void SMenuScreeen()
    {
        while (true)
        {
            AnsiConsole.Clear();
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("              Welcome LaundryMate!            ");
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("  Branch: " + Branches.Current);
            Console.WriteLine("\n  [1] Take Order");
            Console.WriteLine("  [2] View Table");
            Console.WriteLine("  [3] Update Order Status");
            Console.WriteLine("  [4] Machine Status");
            Console.WriteLine("  [5] View Holding Area");
            Console.WriteLine("  [6] Mark as Claimed");
            Console.WriteLine("  [7] Mark as Unclaimed");
            Console.WriteLine("  [8] Log Out");
            Console.Write("\nEnter your choice: ");
            string num = Console.ReadLine();

            if (num == "1")
            {
                TakeOrder();
            }
            else if (num == "2")
            {
                ViewQueue();
            }
            else if (num == "3")
            {
                UpdateOrderStatus();
            }
            else if (num == "4")
            {
                ChangeMachineStatus();
            }
            else if (num == "5")
            {
                new BranchManagerMenu().ViewHolding();
            }
            else if (num == "6")
            {
                new BranchManagerMenu().ClaimLaundry();
            }
            else if (num == "7")
            {
                new BranchManagerMenu().MarkUnclaimed();
            }
            else if (num == "8")
            {
                break;
            }
            else
            {
                Console.WriteLine("Invalid choice.");
                Console.WriteLine("Press any key and try again.");
                Console.ReadKey();
            }
        }
    }

   
    static void ViewQueue()
    {
        if (!File.Exists("LaundryQueue.txt"))
        {
            AnsiConsole.Clear();
            AnsiConsole.MarkupLine("[grey]No transactions yet.[/]");
            Console.WriteLine("\nPress any key to go back...");
            Console.ReadKey();
            return;
        }

        string search = "";

        while (true)
        {
            AnsiConsole.Clear();
            QueueManager.DisplayQueue(search);

            search = Search.Ask();
            if (search == null) break;
        }
    }

    static string BuildReceipt(LaundryOrder L, Payment P)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();

        sb.AppendLine("====================Customer's Details====================");
        sb.AppendLine("Customer's ID: " + L.Customer.CustomerID);
        sb.AppendLine("Customer's Name: " + L.Customer.Name);
        sb.AppendLine("Contact Number: " + L.Customer.ContactNumber);
        sb.AppendLine("======================Order Details=======================");
        sb.AppendLine("Order ID: " + L.OrderID);
        sb.AppendLine("Service Type: " + L.ServiceType);
        sb.AppendLine("Type of Item: " + L.ItemType);
        sb.AppendLine("Weight of the Load (kg): " + L.LaundryLoad);

        if (L.ServiceType != "Onsite")
        {
            if (L.ItemType == "Standard")
                sb.AppendLine("Service Option: " + (L.DropIroning ? "Ironing" : "Folding"));
            sb.AppendLine("Rush Order: " + (L.Rush ? "Yes (+P" + LaundryOrder.RushFee.ToString("f2") + ")" : "No"));
            sb.AppendLine("Pick-up Schedule: " + L.PickUpSchedule.ToString("MMMM dd, yyyy - hh:mm tt"));
            sb.AppendLine(Holding.PolicyText());
        }

        sb.AppendLine("Machine: " + L.MachineID);
        sb.AppendLine("Total Cost: " + L.TotalCost.ToString("f2"));
        sb.AppendLine("=====================Payment Details======================");
        sb.AppendLine("Amount Due: " + P.AmountDue.ToString("f2"));
        sb.AppendLine("Amount Paid: " + P.AmountPaid.ToString("f2"));
        sb.AppendLine("Change: " + P.Change.ToString("f2"));
        sb.AppendLine(P.PaymentStatus);
        sb.AppendLine("======================Order Status========================");
        sb.AppendLine("Order Status: Pending");

        return sb.ToString().TrimEnd();
    }

    public static string BuildRowReceipt(string[] p, bool complete)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();

        sb.AppendLine("====================Customer's Details====================");
        sb.AppendLine("Customer's ID: " + p[10]);
        sb.AppendLine("Customer's Name: " + p[1]);
        sb.AppendLine("Contact Number: " + p[11]);
        sb.AppendLine("======================Order Details=======================");
        sb.AppendLine("Order ID: " + p[0]);
        sb.AppendLine("Service Type: " + p[8]);
        sb.AppendLine("Type of Item: " + p[7]);
        sb.AppendLine("Weight of the Load (kg): " + p[12]);

        if (p[8] != "Onsite")
        {
            if (p[7] == "Standard")
                sb.AppendLine("Service Option: " + p[6].Replace(" + Rush", ""));
            sb.AppendLine("Rush Order: " + (p[6].Contains("Rush") ? "Yes" : "No"));
            sb.AppendLine("Pick-up Schedule: " + p[13]);
            sb.AppendLine(Holding.PolicyText());
        }

        sb.AppendLine("Machine: " + p[2]);
        sb.AppendLine("Total Cost: " + p[3]);
        sb.AppendLine("=====================Payment Details======================");
        sb.AppendLine(p[4]);
        sb.AppendLine("======================Order Status========================");

        if (complete)
        {
            sb.AppendLine("Order Status: Complete");
            sb.AppendLine("Your laundry is ready. Please pick it up. Thank you for choosing LaundryMate!");
        }
        else
        {
            sb.AppendLine("Order Status: Pending");
        }

        return sb.ToString().TrimEnd();
    }

   
    public static void SaveNotificationsTable()
    {
        var table = new Table();
        table.Border(TableBorder.Rounded);
        table.Title("Notifications");
        table.AddColumn("Customer");
        table.AddColumn("OrderID");
        table.AddColumn("Receipt");

        if (File.Exists("Notifications.txt"))
        {
            foreach (string line in File.ReadAllLines("Notifications.txt"))
            {
                if (line.Trim() == "") continue;

                string[] p = line.Split(new char[] { '|' }, 3);
                if (p.Length < 3) continue;

                table.AddRow(Markup.Escape(p[0]), p[1], Markup.Escape(p[2].Replace("~", "\n")));
            }
        }

        TableFile.Save("NotificationsTable.txt", table);
    }

    public static void TakeOrder()
    {
        while (true)
        {
            int customerID = 1;
            int orderID = 1;

            if (File.Exists("IDCounter.txt"))
            {
                string[] id = File.ReadAllLines("IDCounter.txt");
                int a, b;
                if (id.Length >= 2 && int.TryParse(id[0], out a) && int.TryParse(id[1], out b))
                {
                    customerID = a + 1;
                    orderID = b + 1;
                }
            }

            WashingMachine.LoadMachine();

            AnsiConsole.Clear();
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("              Welcome LaundryMate!            ");
            Console.WriteLine("----------------------------------------------");

            bool anyVacant = false;
            foreach (WashingMachine m in WashingMachine.All())
                if (m.CheckAvailability()) anyVacant = true;

            if (!anyVacant)
            {
                Console.WriteLine("\nAll machines are in use. Free one using Update Order Status or Machine Status first.");
                Console.ReadKey();
                return;
            }

            Console.Write("\nService Type (Onsite or Drop-off) | Press Enter to go back: ");
            string svc = (Console.ReadLine() ?? "").Trim().ToLower();
            while (svc != "" && svc != "onsite" && svc != "drop-off" && svc != "drop")
            {
                Console.Write("Invalid. Type Onsite or Drop-off | Press Enter to go back: ");
                svc = (Console.ReadLine() ?? "").Trim().ToLower();
            }

            if (svc == "") return;

            bool isDrop = svc != "onsite";
            string service = isDrop ? "Drop-off" : "Onsite";

            string name = "Walk-in";
            string contact = "----";
            DateTime pick = default;
            DateTime orderDate = DateTime.Now;
            bool ironing = false;
            bool rush = false;

            if (isDrop)
            {
                Console.WriteLine("\n----------------------------------------------------------");
                name = Input.ReadText("Enter Customer's Name: ");
                contact = Input.ReadText("Enter Customer's Contact Number: ");
            }

            string item = Input.ReadItem();

            double load = Input.ReadDouble("Weight of the Load (kg): ");
            while (load > WashingMachine.capacity)
                load = Input.ReadDouble("Too heavy. Machine capacity is " + WashingMachine.capacity + "kg. Weight of the Load (kg): ");

            if (isDrop)
            {
                pick = Input.ReadDateTime("Enter pickup schedule (MM/dd/yyyy HH:mm): ");

                if (item == "Standard")
                {
                    Console.Write("Fold or Iron: ");
                    ironing = Console.ReadLine().Trim().ToLower() == "iron";
                }

                string r = "";
                while (r != "Y" && r != "N")
                {
                    Console.Write("Rush order? (+P" + LaundryOrder.RushFee.ToString("f2") + ") (Y/N): ");
                    r = (Console.ReadLine() ?? "").Trim().ToUpper();
                }
                rush = r == "Y";
            }

            Console.WriteLine();
            WashingMachine.DisplayTable();

            WashingMachine selected = null;

            while (selected == null)
            {
                int mID = Input.ReadInt("Enter Machine ID: ");
                WashingMachine found = null;

                foreach (WashingMachine m in WashingMachine.All())
                    if (m.machineID == mID) found = m;

                if (found == null)
                    Console.WriteLine("Machine ID not found. Please try again.");
                else if (!found.CheckAvailability())
                    Console.WriteLine("Machine " + found.machineID + " is already in use! Select another machine.");
                else
                    selected = found;
            }

            LaundryOrder L = new LaundryOrder(orderID, service, item, load, pick, ironing);
            L.OrderDate = orderDate;
            L.Rush = rush;
            double cost = L.CalculateCost();

            Payment P = new Payment();
            P.ProcessPayment(cost);

            selected.UpdateMachineStatus();
            Console.WriteLine("Machine " + selected.machineID + " is now in use.");

            OrderStatus S = new OrderStatus(orderID);

            L.Customer = new Customer(customerID, name, contact);
            L.MachineID = selected.machineID;
            L.PaymentStatus = P.PaymentStatus;
            L.OrderStatus = S.Status;
            L.Option = (L.DropIroning ? "Ironing" : "Folding") + (L.Rush ? " + Rush" : "");

            string receipt = BuildReceipt(L, P);
            Console.WriteLine("\n" + receipt);

            string account = L.Customer.Name.Trim();

            if (isDrop && account.ToLower() != "walk-in")
            {
                bool ok = Notice.Send(account, L.OrderID.ToString(), receipt);

                if (ok)
                    Console.WriteLine("\nReceipt sent to " + account + "'s account (saved and checked).");
                else
                    Console.WriteLine("\nWARNING: the receipt could not be saved in " + account + "'s account.");
            }
            else
            {
                Console.WriteLine("\n(Onsite order: the customer is not notified.)");
            }

            Holding.EnsureBaseline();      
            QueueManager.AddQueue(L);

            
            if (isDrop && pick.Date < DateTime.Now.Date)
            {
                Holding.Write(L.OrderID.ToString(), L.Customer.Name, "Late Entry");
            }

            File.WriteAllLines("IDCounter.txt", new string[] { customerID.ToString(), orderID.ToString() });

            Console.Write("\nProceed to the next? (Y/N): ");
            if (Console.ReadLine().ToUpper() != "Y") break;
        }
    }

  
    static int PrintOrders(string[] lines, string search)
    {
        var table = new Table();
        table.Border(TableBorder.Rounded);
        table.Title("Orders - " + Markup.Escape(Branches.Current));
        table.AddColumn("OrderID");
        table.AddColumn("Name");
        table.AddColumn("Item");
        table.AddColumn("Service");
        table.AddColumn("Machine");
        table.AddColumn("Status");

        for (int i = 1; i < lines.Length; i++)
        {
            string[] p = lines[i].Split('|');
            if (p.Length < 14) continue;
            if (!Search.Matches(p[1], search)) continue;

            string status = p[5] == "Complete" ? "[green]Complete[/]" : "[yellow]" + Markup.Escape(p[5]) + "[/]";
            table.AddRow(p[0], Markup.Escape(p[1]), Markup.Escape(p[7]), Markup.Escape(p[8]), p[2], status);
        }

        AnsiConsole.Write(table);

        if (table.Rows.Count == 0)
            AnsiConsole.MarkupLine("[grey]No match found.[/]");

        return table.Rows.Count;
    }

    
    public static void UpdateOrderStatus()
    {
        if (!File.Exists("LaundryQueue.txt"))
        {
            AnsiConsole.Clear();
            Console.WriteLine("No orders yet.");
            Console.ReadKey();
            return;
        }

        while (true)
        {
            AnsiConsole.Clear();
            PrintOrders(File.ReadAllLines("LaundryQueue.txt"), "");

            string search = Search.Ask();
            if (search == null) return;

            while (true)
            {
                AnsiConsole.Clear();
                PrintOrders(File.ReadAllLines("LaundryQueue.txt"), search);

                Console.Write("\nEnter Order ID to mark as Complete | Press Enter to search again: ");
                string id = (Console.ReadLine() ?? "").Trim();
                if (id == "") break;

                CompleteOrder(id, search);
            }
        }
    }

   
    static void CompleteOrder(string id, string search)
    {
        string[] lines = File.ReadAllLines("LaundryQueue.txt");
        int idx = -1;

        for (int i = 1; i < lines.Length; i++)
        {
            string[] q = lines[i].Split('|');
            if (q.Length >= 14 && q[0] == id)
            {
                idx = i;
                break;
            }
        }

        if (idx == -1 || !Search.Matches(lines[idx].Split('|')[1], search))
        {
            Console.WriteLine("Order ID not found in the results above.");
            Console.ReadKey();
            return;
        }

        string[] p = lines[idx].Split('|');
        string service = p[8];
        string custName = p[1].Trim();
        bool already = p[5] == "Complete";

        if (already)
        {
            if (service != "Drop-off")
            {
                Console.WriteLine("This onsite order is already Complete.");
                Console.ReadKey();
                return;
            }

            Console.Write("Already Complete. Send the Complete message to the customer again? (Y/N): ");
            if ((Console.ReadLine() ?? "").Trim().ToUpper() != "Y") return;
        }
        else
        {
            p[5] = "Complete";
            lines[idx] = string.Join("|", p);

            int mID;
            if (int.TryParse(p[2], out mID) && mID >= 1 && mID <= 6)
            {
                WashingMachine.LoadMachine();
                WashingMachine.All()[mID - 1].status = "Vacant";
                WashingMachine.SaveMachine();
            }

            File.WriteAllLines("LaundryQueue.txt", lines);
            QueueManager.SaveQueueTable();
            new AdminMenu().SaveSalesTables();
        }

        bool notify = service == "Drop-off" && custName != "" && custName.ToLower() != "walk-in";

        if (!notify)
        {
            Holding.SaveTable();
            Console.WriteLine("\nOrder " + id + " is now Complete and its machine is Vacant.");
            Console.WriteLine("No notification sent (only Drop-off customers are notified).");
            Console.ReadKey();
            return;
        }

        
        if (!already) Holding.Write(p[0], custName, "Ready for Pickup");
        Holding.SaveTable();

        bool ok = Notice.Send(custName, id, "COMPLETE:" + BuildRowReceipt(p, true));

        Holding.AutoMessages();     
        Holding.SaveTable();

        string[] held = Holding.Find(id);
        string place = held == null ? "the holding area" : Holding.StageName(Holding.StageOf(held));

        Console.WriteLine("\nOrder " + id + " is now Complete, its machine is Vacant, and it is now in: " + place + ".");
        Console.WriteLine(ok
            ? "The customer was notified (message saved in " + custName + "'s account and checked)."
            : "WARNING: the customer message could not be saved. Try again with the same Order ID.");
        Console.ReadKey();
    }

    public static void ChangeMachineStatus()
    {
        AnsiConsole.Clear();
        WashingMachine.LoadMachine();
        WashingMachine.DisplayTable();

        Console.Write("Enter Machine ID to set as Vacant | Press Enter to go back: ");
        string input = (Console.ReadLine() ?? "").Trim();
        if (input == "") return;

        int id;

        if (!int.TryParse(input, out id) || id < 1 || id > 6)
        {
            Console.WriteLine("Invalid machine ID.");
            Console.ReadKey();
            return;
        }

        WashingMachine m = WashingMachine.All()[id - 1];

        if (m.CheckAvailability())
        {
            Console.WriteLine("Machine " + id + " is already Vacant.");
        }
        else
        {
            m.status = "Vacant";
            WashingMachine.SaveMachine();
            Console.WriteLine("Machine " + id + " is now Vacant.");
        }

        Console.ReadKey();
    }
}

class CustomerAcc
{
    
    static List<string[]> Messages(string customerName)
    {
        List<string[]> list = new List<string[]>();

        foreach (string b in Branches.Names)
        {
            string file = Path.Combine(Branches.Root, b, "Notifications.txt");
            if (!File.Exists(file)) continue;

            string[] lines;

            try
            {
                lines = File.ReadAllLines(file);
            }
            catch (IOException)
            {
                continue;
            }

            for (int i = lines.Length - 1; i >= 0; i--)
            {
                if (lines[i].Trim() == "") continue;

                string[] p = lines[i].Split(new char[] { '|' }, 3);
                if (p.Length < 3) continue;
                if (p[0].Trim().ToLower() != customerName.Trim().ToLower()) continue;

                list.Add(new string[] { b, p[1], p[2] });
            }
        }

        return list;
    }

    public void CMenuScreeen(string customerName)
    {
        while (true)
        {
            int count = Messages(customerName).Count;

            AnsiConsole.Clear();
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("              Welcome LaundryMate!            ");
            Console.WriteLine("----------------------------------------------");
            Console.WriteLine("  Customer: " + customerName);
            Console.WriteLine("\n  [1] Notifications (" + count + ")");
            Console.WriteLine("  [2] Log Out");

            Console.Write("\nEnter your choice: ");
            string num = Console.ReadLine();

            if (num == "1")
            {
                Notification(customerName);
            }
            else if (num == "2")
            {
                break;
            }
            else
            {
                Console.WriteLine("Invalid choice.");
                Console.WriteLine("Press any key and try again.");
                Console.ReadKey();
            }
        }
    }

    public void Notification(string customerName)
    {
        AnsiConsole.Clear();

        Console.WriteLine("================================");
        Console.WriteLine("     Welcome, " + customerName + "!");
        Console.WriteLine("================================");

        List<string[]> messages = Messages(customerName);

        if (messages.Count == 0)
        {
            Console.WriteLine("\nNo notifications yet.");
            Console.ReadKey();
            return;
        }

        foreach (string[] m in messages)
        {
            string text = m[2];

            if (text.StartsWith("COMPLETE:"))
            {
                Console.WriteLine("\n*** ORDER COMPLETE - Branch: " + m[0] + " ***");
                Console.WriteLine(text.Substring(9).Replace("~", "\n"));
            }
            else if (text.StartsWith("REMINDER:"))
            {
                Console.WriteLine("\n*** LAUNDRY REMINDER - Branch: " + m[0] + " ***");
                Console.WriteLine(text.Substring(9).Replace("~", "\n"));
            }
            else if (text.StartsWith("CLAIMED:"))
            {
                Console.WriteLine("\n*** LAUNDRY PICKED UP - Branch: " + m[0] + " ***");
                Console.WriteLine(text.Substring(8).Replace("~", "\n"));
            }
            else
            {
                Console.WriteLine("\n*** NEW RECEIPT (Order Pending) - Branch: " + m[0] + " ***");
                Console.WriteLine(text.Replace("~", "\n"));
            }

            Console.WriteLine("-----------------------------------------------");
        }

        Console.WriteLine("\n" + messages.Count + " message(s). Thank you for choosing LaundryMate!");
        Console.ReadKey();
    }
}

class Program
{
    static void Main(string[] args)
    {
        try
        {
            Branches.Setup();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Could not create the data folders: " + ex.Message);
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
            return;
        }

        try
        {
            System.Diagnostics.Process.Start("explorer.exe", Branches.Root);
        }
        catch { }

        try
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            int width = Math.Min(200, Console.LargestWindowWidth);
            Console.SetBufferSize(width + 5, 3000);
            Console.SetWindowSize(width, Console.WindowHeight);
        }
        catch { }

        SampleData.LoadAll();
        RefreshAllTables();

        while (true)
        {
            try
            {
                string role;
                string name;
                string branch;

                if (!LoginScreen(out role, out name, out branch)) break;

                if (role == "Owner")
                    Run(() => new AdminMenu().AMenuScreeen());
                else if (role == "Customer")
                    Run(() => new CustomerAcc().CMenuScreeen(name));   
                else
                    DirectBranch(role, branch);       
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }
    }

    static void ShowError(Exception ex)
    {
        Console.WriteLine();
        Console.WriteLine("----------------------------------------------");
        Console.WriteLine("  Something went wrong: " + ex.Message);
        Console.WriteLine("----------------------------------------------");
        Console.WriteLine("Press any key to continue...");
        Console.ReadKey();
    }

    static void Run(Action menu)
    {
        try
        {
            menu();
        }
        catch (IOException ex)
        {
            Console.WriteLine("\nFile error: " + ex.Message);
            Console.WriteLine("Make sure no file is open in another program.");
            Console.ReadKey();
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.WriteLine("\nAccess denied: " + ex.Message);
            Console.ReadKey();
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    static bool LoginScreen(out string role, out string name, out string branch)
    {
        while (true)
        {
            role = null;
            name = null;
            branch = null;

            Console.Clear();
            Console.WriteLine("================================");
            Console.WriteLine("           Log In Account       ");
            Console.WriteLine("================================");
            Console.WriteLine();

            int top = Console.CursorTop;

            Console.WriteLine("Username: ");
            Console.WriteLine("Password: ");
            Console.WriteLine();
            Console.WriteLine("Press Enter to exit");

            Console.SetCursorPosition(10, top);
            string U = (Console.ReadLine() ?? "").Trim();
            if (U == "") return false;

            Console.SetCursorPosition(10, top + 1);
            string P = Console.ReadLine() ?? "";

            try
            {
                if (U == "Owner" && P == "Owner123")
                {
                    role = "Owner";
                    name = "Owner";
                    return true;
                }

                
                string[] acc = FindAccount(U, P);
                if (acc != null)
                {
                    role = (acc[2].Trim() == "Worker" || acc[2].Trim() == "Staff") ? "Staff" : acc[2].Trim();
                    name = U;
                    branch = acc[3];
                    return true;
                }

               
                string[] order = LoginCustomer(U, P);
                if (order != null)
                {
                    role = "Customer";
                    name = order[1];
                    return true;
                }
            }
            catch (Exception ex)
            {
                ShowError(ex);
                continue;
            }

            Console.SetCursorPosition(0, top + 4);
            Console.WriteLine("Invalid Username or Password.");
            Console.ReadKey();
        }
    }

    
    static void DirectBranch(string role, string branch)
    {
        try
        {
            Branches.Enter(branch);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Could not open the " + branch + " branch: " + ex.Message);
            Console.ReadKey();
            return;
        }

        if (role == "BManager") Run(() => new BranchManagerMenu().BMenuScreeen());
        else if (role == "Staff") Run(() => new StaffMenu().SMenuScreeen());
    }

    static void RefreshAllTables()
    {
        foreach (string b in Branches.Names)
        {
            try
            {
                Branches.Enter(b);
                RefreshTables();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Could not refresh the " + b + " branch: " + ex.Message);
            }
        }
    }

    static void RefreshTables()
    {
        try
        {
            AdminMenu a = new AdminMenu();
            a.SaveAccountsTable(a.LoadAccounts());

            BranchManagerMenu b = new BranchManagerMenu();
            b.SaveStaff(b.LoadStaff());
            b.SaveAttendance(b.LoadAttendance());

            WashingMachine.LoadMachine();
            WashingMachine.SaveMachine();

            QueueManager.SaveQueueTable();
            StaffMenu.SaveNotificationsTable();
            a.SaveSalesTables();

            Holding.EnsureBaseline();
            Holding.AutoMessages();
            Holding.SaveTable();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Table refresh error: " + ex.Message);
        }
    }

    
    static string[] FindAccount(string user, string pass)
    {
        AdminMenu helper = new AdminMenu();

        foreach (string[] a in helper.LoadAccounts())
        {
            if (a[0].Trim().ToLower() == user.Trim().ToLower() && a[1].Trim() == pass.Trim())
                return a;
        }

        return null;
    }

    static string[] LoginCustomer(string name, string id)
    {
        foreach (string b in Branches.Names)
        {
            string file = Path.Combine(Branches.Root, b, "LaundryQueue.txt");
            if (!File.Exists(file)) continue;

            string[] lines;

            try
            {
                lines = File.ReadAllLines(file);
            }
            catch (IOException ex)
            {
                Console.WriteLine("Could not read the orders of " + b + ": " + ex.Message);
                continue;
            }

            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Trim() == "") continue;

                string[] p = lines[i].Split('|');
                if (p.Length < 11) continue;

                if (p[1].Trim().ToLower() == name.Trim().ToLower() &&
                    (p[0] == id.Trim() || p[10] == id.Trim()))
                    return p;
            }
        }

        return null;
    }
}
