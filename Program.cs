using System;
using System.Data;
using MySqlConnector;
using System.Text.Json;
using System.Xml.Linq;
using System.Text.Json.Serialization.Metadata;
using System.Text.RegularExpressions;
using System.Text;
using System.Text.Unicode;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using static System.Runtime.InteropServices.JavaScript.JSType;
using System.Collections.Generic;
///////////////////////////////////

//string[] args = Environment.GetCommandLineArgs();

Console.WriteLine("Starting OBBS Pairing");

string host = "136.49.105.220";
int port = 33499;
string user = "obbsweb";
string pass = "obbsweb";
string[] dbs = new string[2];
dbs[0] = "obbs";
dbs[1] = "itis";

int MAXSPECIESINDEX = 1271867;
MAXSPECIESINDEX = 5000000;
MAXSPECIESINDEX = 10000000;

var idjsonprimitive = new
{
    CommonName = "",
    ScientificName = "",
    ITIS = 0,
    NCBI = 0,
    iNaturalist = 0,
    OToL = 0,
    CoL = 0,
    GBIF = 0,
    INPN = 0,
    IUCN = 0,
    WoRMS = 0
};

//Console.WriteLine("Press \"I\" to run incremental assaignment from ITIS on " + host + ":" + port.ToString());
//Console.WriteLine("Press \"G\" to run incremental assaignment from GBIF on " + host + ":" + port.ToString());

Console.WriteLine("VERSION 2: No input required - The program automatically updates with the required information.");
Console.WriteLine("There may be 404 errors at times or even periods of just 404s, nothing is wrong - those are intentional.");

string action;

try
{
    if (args[0] != null || args[1] != null)
    {
        action = "A";
    }
    else
    {
        //action = Console.ReadKey().Key.ToString();
    }
}
catch (Exception)
{
    Console.WriteLine("SKIPPING READKEY");
    //action = Console.ReadKey().Key.ToString();
}

MySqlConnection conn1 = new MySqlConnection("Server=" + host + "; Port=" + port.ToString() + "; Database=" + dbs[0] + "; User=" + user + "; Password=" + pass);

MySqlConnection conn2 = new MySqlConnection("Server=" + host + "; Port=" + port.ToString() + "; Database=" + dbs[1] + "; User=" + user + "; Password=" + pass + ";");

using HttpClient client = new HttpClient();

conn1.Open();

action = "VER2";

Thread[] threads = new Thread[10000];

//conn2.Open();
//check action
#region
if (action == "I")
{
    Console.WriteLine("");
    Console.WriteLine("Running action I");
    for (int i = 0; i < MAXSPECIESINDEX; i++)
    {
        Action(i);
    }
}
else if (action == "G")
{
    //conn2.Close();
    Console.WriteLine("");
    Console.WriteLine("Running action G");
    Console.WriteLine("Input Row Number Start: (Input only an integer between 1 and 100,000 then press enter)");
    int ind = Convert.ToInt32(Console.ReadLine());
    Console.WriteLine("Input Row Number End: (Input only an integer between 1 and 100,000 then press enter)");
    int ind2 = Convert.ToInt32(Console.ReadLine());
    for (int i = ((ind * 100) - 100); i < (ind2 * 100); i++)
    {
        Action2(i);
    }
    Console.WriteLine("Complete- Please record this in the compute assaignment spreadsheet.");
    Console.WriteLine("Press enter to close.");
}
else if (action == "A")
{
    Console.WriteLine("");
    Console.WriteLine("Running action G variant A");
    int ind2 = int.Parse(args[0]);
    int ind1 = int.Parse(args[1]);
    //Console.WriteLine(ind2);
    //Console.WriteLine(ind1);
    Console.WriteLine("starting at " + (((ind2 + (-10 + 10 * ind1)) * 100) - 100).ToString());
    Console.WriteLine("going to " + (((ind2 + (-11 + 10 * ind1)) + 10) * 100).ToString());
    for (int i = (((ind2 + (-10 + 10 * ind1)) * 100) - 100); i < (((ind2 + (-11 + 10 * ind1)) + 10) * 100); i++)
    {
        Action2(i);
    }
}
else if (action == "B")
{
    Console.WriteLine("");
    Console.WriteLine("Running action G variant B");
    string stri = Console.ReadLine();
    for (int i = Convert.ToInt32(stri); i < MAXSPECIESINDEX; i++)
    {
        Action2(i);
        Console.WriteLine("Most recently written GBIF: " + i.ToString());
    }
}
else if (action == "VER2")
{
    ActionVer2();
}
else if (action == "INIT2")
{
    for (int i1 = 0; i1 < 1260; i1++)
    {
        /*threads[i1] = new Thread(() =>
        {
            Console.WriteLine("RAN" + i1.ToString());
            //Thread.CurrentThread.IsBackground = false;
            initclaimtrackerT(0+i1);
            Console.WriteLine("RAN" + i1.ToString());
        });
        threads[i1].Start();
        Console.WriteLine("AAAAAAAAAAAAAAAAAAAAAA");*/
        //initclaimtrackerT(i);
        //initclaimtracker(i1);

        initclaimtrackerT2(i1);
    }
    //Console.WriteLine("ALLSTA");
}
#endregion

void Action(int i = 0) {
    Console.WriteLine("THIS SHOULD NOT BE USED IT WILL OVERWRITE ORGANISM TABLE");
    return;
    string sql = "SELECT `completename`, `tsn` FROM `longnames` WHERE `tsn` = " + Convert.ToString((50 + i)) + ";";

    MySqlCommand command = new MySqlCommand(sql, conn2);
    MySqlDataReader reader = command.ExecuteReader();
    string jsonData = "";
    while (reader.Read())
    {
        Console.WriteLine($"completename: {reader["completename"]}");
        var jsoniddata = new
        {
            CommonName = "",
            ScientificName = reader["completename"],
            ITIS = reader["tsn"],
            NCBI = 0,
            iNaturalist = 0,
            OToL = 0,
            CoL = 0,
            GBIF = 0,
            INPN = 0,
            IUCN = 0,
            WoRMS = 0
        };
        jsonData = JsonSerializer.Serialize(jsoniddata);        

        sql = "INSERT INTO `organism`(`obbsid`, `sciname`, `id`, `data`) VALUES (" + (i+1).ToString() + ",\"" + reader["completename"] + "\",'" + jsonData + "','{\"URI\":[]}')";
    }
    if (jsonData == "") { 
        Console.WriteLine("Did not write " + (i+1).ToString() + ": ITIS row empty");
        reader.Close();
        return;
    }
    Console.WriteLine(jsonData);
    command = new MySqlCommand(sql, conn1);
    reader.Close();
    reader = command.ExecuteReader();
    reader.Close();
    Console.WriteLine("Wrote " + (i+1).ToString() + " to OBBS ID");
}

void Action2(int i = 0) {
    int gbifid = i + 1;
    int obbsid = 0;

    string uri = "https://api.gbif.org/v1/species/" + gbifid.ToString() + "/name";

    string responseBody = "";

    //get gbif sci name
    try
    {
        responseBody = client.GetStringAsync(uri).Result;
    }
    catch (Exception e)
    {
        Console.WriteLine(e);
        return;
    }

    JsonElement gbifres = JsonSerializer.Deserialize<JsonElement>(responseBody);

    //check sci name against obbs
    string sql = "SELECT `sciname`, `id` FROM `organism` WHERE `sciname` = '" + gbifres.GetProperty("canonicalName") + "';";
    MySqlCommand command = new MySqlCommand(sql, conn1);
    MySqlDataReader reader = command.ExecuteReader();
    JsonElement json = new JsonElement();
    bool red = true;
    while (reader.Read()) {
        json = JsonSerializer.Deserialize<JsonElement>((string)reader["id"]);
        red = false;
    }
    if (red) {
        //make new entry
        reader.Close();
        sql = "SELECT MAX(`obbsid`) FROM `organism`;";
        command = new MySqlCommand(sql, conn1);
        reader = command.ExecuteReader();
        while (reader.Read()) {
            obbsid = (int)reader["MAX(`obbsid`)"]+1;
        }
        if (obbsid == 0)
        {
            reader.Close();
            Console.WriteLine("Error at GBFID: " + gbifid.ToString());
            return;
        }
        reader.Close();

        var jsoniddata2 = new
        {
            CommonName = "",
            ScientificName = gbifres.GetProperty("canonicalName"),
            ITIS = 0,
            NCBI = 0,
            iNaturalist = 0,
            OToL = 0,
            CoL = 0,
            GBIF = gbifid,
            INPN = 0,
            IUCN = 0,
            WoRMS = 0
        };

        sql = "INSERT INTO `organism`(`obbsid`, `sciname`, `id`, `data`) VALUES (" + obbsid.ToString() + ",\"" + gbifres.GetProperty("canonicalName") + "\",'" + JsonSerializer.Serialize(jsoniddata2) + "','{\"URI\":[]}')";
        command = new MySqlCommand(sql, conn1);
        reader = command.ExecuteReader();
        Console.WriteLine("Wrote new entry with (gbif, obbs): " + gbifid.ToString() + " - " + obbsid.ToString());
        reader.Close();
        return;
    }
    var longname = json.GetProperty("ScientificName");
    
    //get common name
    var shortname = "";

    //get ncbi
    var ncbi = 0;

    //get inat
    var inat = 0;

    //get otol
    var otol = 0;

    //get col
    var col = 0;

    //get gbif
    var gbif = gbifid;

    //get inpn
    var inpn = 0;

    //get iucn
    var iucn = 0;

    //get worms
    var worms = 0;

    var jsoniddata = new
    {
        CommonName = shortname,
        ScientificName = json.GetProperty("ScientificName"),
        ITIS = json.GetProperty("ITIS"),
        NCBI = ncbi,
        iNaturalist = inat,
        OToL = otol,
        CoL = col,
        GBIF = gbif,
        INPN = inpn,
        IUCN = iucn,
        WoRMS = worms
    };

    sql = "UPDATE `organism` SET `id`= '" + JsonSerializer.Serialize(jsoniddata) + "' WHERE `sciname` = '" + gbifres.GetProperty("canonicalName") + "';";
    reader.Close();
    command = new MySqlCommand(sql, conn1);
    reader = command.ExecuteReader();

    Console.WriteLine(json.GetProperty("ScientificName") + " updated to GBIF " + gbif.ToString());

    reader.Close();
}

void Action2a(int i = 0)
{
    Action2(i);
}

void ActionVer2()
{
    //Console.WriteLine("RETUNRED BEFORE IMCOMPLETE SECTION");
    //return;
    //select largest "unclaimed" number range
    string sql = "SELECT `gbif` FROM `initrowclaims` WHERE `claimed` = 1 ORDER BY `initrowclaims`.`gbif` DESC LIMIT 1;";
    MySqlCommand command = new MySqlCommand(sql, conn1);
    MySqlDataReader reader = command.ExecuteReader();
    int i = 0;
    while (reader.Read())
    {
        //Console.WriteLine($"gbif: {reader["gbif"]}");
        i = (int)reader["gbif"];
    }
    reader.Close();
    if (i > 10000000)
    {
        Console.WriteLine("Inital database population is complete thank you for your help!");
        return;
    }
    i += 1;
    Console.WriteLine("Now running database population starting at: " + i.ToString());
    while (i <= 10000000)
    {
        reader = command.ExecuteReader();
        while (reader.Read())
        {
            //Console.WriteLine($"gbif: {reader["gbif"]}");
            i = (int)reader["gbif"]+1;
        }
        reader.Close();
        try
        {
            Claim(i);
        }
        catch (Exception)
        {
            Console.WriteLine("Uh oh! You started the program RIGHT after someone else - you'll be given an offset of 1.");
            i++;
        }
        Action2(i);
        i++;
    }
    //run action 2 using range

}

void Claim(int i)
{
    string sql = "INSERT INTO `initrowclaims` (`gbif`, `claimed`, `complete`, `claimip`, `timestamp`) VALUES (" + i.ToString() + ", '1', '1', '0', '0');";
    MySqlCommand command = new MySqlCommand(sql, conn1);
    MySqlDataReader reader = command.ExecuteReader();
    reader.Close();
}

void initclaimtracker(int i, MySqlConnection conn3)
{
    string sql = "INSERT INTO `initrowclaims` (`gbif`, `claimed`, `complete`, `claimip`, `timestamp`) VALUES ("+ i.ToString() + ", '1', '1', '0', '0');";
    MySqlCommand command = new MySqlCommand(sql, conn3);
    MySqlDataReader reader = command.ExecuteReader();
    reader.Close();
}

void initclaimtrackerT(int i)
{
    Console.WriteLine("ran" + i.ToString());
    MySqlConnection conn3 = new MySqlConnection("Server=" + host + "; Port=" + port.ToString() + "; Database=" + dbs[0] + "; User=" + user + "; Password=" + pass);
    conn3.Open();
    for (int i2 = 1; i2 < 1000; i2++)
    {
        Console.WriteLine((i * 1000).ToString() + "+" + i2.ToString());
        initclaimtracker((i * 1000) + i2, conn3);
        Console.WriteLine((i * 1000) + i2);
    }
    conn3.Close();
}

void initclaimtrackerT2(int i)
{
    string sql = "";
    Console.WriteLine("ran" + i.ToString());
    for (int i2 = 0; i2 < 500; i2++)
    {
        sql += "INSERT INTO `initrowclaims` (`gbif`, `claimed`, `complete`, `claimip`, `timestamp`) VALUES (" + (i * 1000 + i2).ToString() + ", '1', '1', '0', '0');";
    }
    Console.WriteLine(sql);
    MySqlCommand command = new MySqlCommand(sql, conn1);
    MySqlDataReader reader = command.ExecuteReader();
    reader.Close();
    Console.WriteLine("done");
    for (int i2 = 500; i2 < 1000; i2++)
    {
        sql += "INSERT INTO `initrowclaims` (`gbif`, `claimed`, `complete`, `claimip`, `timestamp`) VALUES (" + (i * 1000 + i2).ToString() + ", '1', '1', '0', '0');";
    }
    Console.WriteLine(sql);
    command = new MySqlCommand(sql, conn1);
    reader = command.ExecuteReader();
    reader.Close();
}


string encodeutf8(string str) {
    UTF8Encoding utf8 = new UTF8Encoding();
    Byte[] encodedBytes = utf8.GetBytes(str);
    string decodedString = utf8.GetString(encodedBytes);
    return decodedString;
}

string encodeascii(string str) {
    ASCIIEncoding ascii = new ASCIIEncoding();
    Byte[] encodedBytes = ascii.GetBytes(str);
    string decodedString = ascii.GetString(encodedBytes);
    return decodedString;
}
///////////////////////////////////
//if (action != "VER2")
{
    Console.ReadKey();
}