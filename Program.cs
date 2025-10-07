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

Console.WriteLine("Starting OBBS Pairing");
///////////////////////////////////

string host = "localhost";
int port = 3306;
string user = "obbsweb";
string pass = "obbsweb";
string[] dbs = new string[2];
dbs[0] = "obbs";
dbs[1] = "itis";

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

Console.WriteLine("Press \"I\" to run incremental assaignment on " + host + ":" + port.ToString());
Console.WriteLine("Press \"Q\" to run search assaignment on " + host + ":" + port.ToString());
string action = Console.ReadKey().Key.ToString();

MySqlConnection conn1 = new MySqlConnection("Server=" + host + "; Port=" + port.ToString() + "; Database=" + dbs[0] + "; User=" + user + "; Password=" + pass);

MySqlConnection conn2 = new MySqlConnection("Server=" + host + "; Port=" + port.ToString() + "; Database=" + dbs[1] + "; User=" + user + "; Password=" + pass + ";");

conn1.Open();

conn2.Open();

if (action == "I") {
    Console.WriteLine("");
    Console.WriteLine("Running action I");
    for (int i = 0; i < 1271867; i++) {
        Action(i);
        //Thread.Sleep(10);
    }
    //Action(17000 - 51);
} else if (action == "Q") {
    Console.WriteLine("");
    Console.WriteLine("Running action Q");
    for (int i = 0; i < 1271867; i++)
    {
        Action2(i);
    }
}

void Action(int i = 0) {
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

        sql = "INSERT INTO `organism`(`obbsid`, `sciname`, `id`, `data`) VALUES (" + (i+1).ToString() + ",\"" + reader["completename"] + "\",'" + jsonData + "','{ }')";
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
    int obbsid = i + 1;
    int itisid;

    string sql = "SELECT `sciname`, `id` FROM `organism` WHERE `obbsid` = " + Convert.ToString((i + 1)) + ";";
    MySqlCommand command = new MySqlCommand(sql, conn1);
    MySqlDataReader reader = command.ExecuteReader();
    JsonElement json;
    while (reader.Read()) {
        json = JsonSerializer.Deserialize<JsonElement>((string)reader["id"]);

        json.GetProperty("");

        sql = "UPDATE `organism` SET `id`= '" + JsonSerializer.Serialize(json) + "' WHERE `obbsid` = " + (i + 1).ToString() + ";";

        Console.WriteLine(json.GetProperty("ScientificName"));
    }
        reader.Close();
}

string encodeutf8(string str) {
    UTF8Encoding utf8 = new UTF8Encoding();
    Byte[] encodedBytes = utf8.GetBytes(str);
    String decodedString = utf8.GetString(encodedBytes);
    return decodedString;
}

string encodeascii(string str) {
    ASCIIEncoding ascii = new ASCIIEncoding();
    Byte[] encodedBytes = ascii.GetBytes(str);
    String decodedString = ascii.GetString(encodedBytes);
    return decodedString;
}
///////////////////////////////////
Console.ReadKey();