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

Console.WriteLine("Press \"I\" to run incremental assaignment from ITIS on " + host + ":" + port.ToString());
Console.WriteLine("Press \"G\" to run incremental assaignment from GBIF on " + host + ":" + port.ToString());
string action;

try
{
    if (args[0] != null || args[1] != null)
    {
        action = "A";
    }
    else
    {
        action = Console.ReadKey().Key.ToString();
    }
}
catch (Exception)
{
    action = Console.ReadKey().Key.ToString();
}

MySqlConnection conn1 = new MySqlConnection("Server=" + host + "; Port=" + port.ToString() + "; Database=" + dbs[0] + "; User=" + user + "; Password=" + pass);

MySqlConnection conn2 = new MySqlConnection("Server=" + host + "; Port=" + port.ToString() + "; Database=" + dbs[1] + "; User=" + user + "; Password=" + pass + ";");

using HttpClient client = new HttpClient();

conn1.Open();

//conn2.Open();
if (action == "I") {
    Console.WriteLine("");
    Console.WriteLine("Running action I");
    for (int i = 0; i < MAXSPECIESINDEX; i++) {
        Action(i);
    }
} else if (action == "G") {
    //conn2.Close();
    Console.WriteLine("");
    Console.WriteLine("Running action G");
    Console.WriteLine("Input Row Number Start: (Input only an integer between 1 and 100,000 then press enter)");
    int ind = Convert.ToInt32(Console.ReadLine());
    Console.WriteLine("Input Row Number End: (Input only an integer between 1 and 100,000 then press enter)");
    int ind2 = Convert.ToInt32(Console.ReadLine());
    for (int i = ((ind*100)-100); i < (ind2*100); i++)
    {
        Action2(i);
    }
    Console.WriteLine("Complete- Please record this in the compute assaignment spreadsheet.");
    Console.WriteLine("Press enter to close.");
} else if (action == "A") {
    Console.WriteLine("");
    Console.WriteLine("Running action G variant A");
    int ind2 = int.Parse(args[0]);
    int ind1 = int.Parse(args[1]);
    //Console.WriteLine(ind2);
    //Console.WriteLine(ind1);
    Console.WriteLine("starting at " + (((ind2 + (-10 + 10 * ind1)) * 100) - 100).ToString());
    Console.WriteLine("going to " + (((ind2 + (-11 + 10 * ind1)) + 10) * 100).ToString());
    for (int i = (((ind2+(-10 + 10 * ind1)) * 100) - 100); i < (((ind2+ (-11 + 10 * ind1)) + 10) * 100); i++)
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
Console.ReadKey();