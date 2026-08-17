
Imports System.Collections.Generic
Imports System.Data
Imports System.Data.SqlClient
Imports System.Configuration
Imports System.IO
Imports System.Security.Cryptography
Imports System.Text
Imports System.Web.Script.Serialization

Partial Class LoginApi

    Inherits System.Web.UI.Page


    '=========================================================
    ' PAGE LOAD
    '=========================================================

    Protected Sub Page_Load(
        ByVal sender As Object,
        ByVal e As EventArgs) Handles Me.Load

        Response.Clear()
        Response.ContentType = "application/json"
        Response.ContentEncoding = Encoding.UTF8


        '=====================================================
        ' ONLY POST IS ALLOWED
        '=====================================================

        If Request.HttpMethod <> "POST" Then

            Response.StatusCode = 405

            WriteResponse(
                False,
                "Only POST method is allowed.",
                Nothing
            )

            Return

        End If


        Try

            LoginUser()

        Catch ex As Exception

            Response.StatusCode = 500

            WriteResponse(
                False,
                "Login error: " & ex.ToString(),
                Nothing
            )

        End Try

    End Sub


    '=========================================================
    ' LOGIN
    '=========================================================

    Private Sub LoginUser()

        '=====================================================
        ' READ JSON REQUEST
        '=====================================================

        Dim json As String = ""

        Using reader As New StreamReader(Request.InputStream)

            json = reader.ReadToEnd()

        End Using


        If String.IsNullOrWhiteSpace(json) Then

            Response.StatusCode = 400

            WriteResponse(
                False,
                "Request body is required.",
                Nothing
            )

            Return

        End If


        '=====================================================
        ' DESERIALIZE JSON
        '=====================================================

        Dim serializer As New JavaScriptSerializer()

        Dim requestData As Dictionary(Of String, Object) = Nothing

        Try

            requestData =
                serializer.Deserialize(
                    Of Dictionary(Of String, Object)
                )(json)

        Catch ex As Exception

            Response.StatusCode = 400

            WriteResponse(
                False,
                "Invalid JSON: " & ex.Message,
                Nothing
            )

            Return

        End Try


        If requestData Is Nothing Then

            Response.StatusCode = 400

            WriteResponse(
                False,
                "Invalid JSON.",
                Nothing
            )

            Return

        End If


        '=====================================================
        ' GET EMAIL
        '=====================================================

        Dim email As String =
            GetJsonValue(
                requestData,
                "email"
            )


        '=====================================================
        ' GET PASSWORD
        '=====================================================

        Dim password As String =
            GetJsonValue(
                requestData,
                "password"
            )


        '=====================================================
        ' VALIDATE EMAIL
        '=====================================================

        If String.IsNullOrWhiteSpace(email) Then

            Response.StatusCode = 400

            WriteResponse(
                False,
                "Please enter your email.",
                Nothing
            )

            Return

        End If


        '=====================================================
        ' VALIDATE PASSWORD
        '=====================================================

        If String.IsNullOrEmpty(password) Then

            Response.StatusCode = 400

            WriteResponse(
                False,
                "Please enter your password.",
                Nothing
            )

            Return

        End If


        '=====================================================
        ' GET CONNECTION STRING
        '=====================================================

        Dim connectionSetting =
            ConfigurationManager.ConnectionStrings(
                "InvestorDB"
            )


        '=====================================================
        ' CHECK CONNECTION STRING
        '=====================================================

        If connectionSetting Is Nothing Then

            Response.StatusCode = 500

            WriteResponse(
                False,
                "Connection string 'InvestorDB' was not found in Web.config.",
                Nothing
            )

            Return

        End If


        Dim conStr As String =
            connectionSetting.ConnectionString


        If String.IsNullOrWhiteSpace(conStr) Then

            Response.StatusCode = 500

            WriteResponse(
                False,
                "Connection string 'InvestorDB' is empty.",
                Nothing
            )

            Return

        End If


        '=====================================================
        ' FIRST: NORMAL USER / ADMIN
        '=====================================================

        Dim userData As Dictionary(Of String, Object) =
            AuthenticateUser(
                email,
                password,
                conStr
            )


        If userData IsNot Nothing Then

            WriteResponse(
                True,
                "Login successful.",
                userData
            )

            Return

        End If


        '=====================================================
        ' SECOND: INVESTOR
        '=====================================================

        Dim investorData As Dictionary(Of String, Object) =
            AuthenticateInvestor(
                email,
                password,
                conStr
            )


        If investorData IsNot Nothing Then

            WriteResponse(
                True,
                "Login successful.",
                investorData
            )

            Return

        End If


        '=====================================================
        ' LOGIN FAILED
        '=====================================================

        Response.StatusCode = 401

        WriteResponse(
            False,
            "Invalid email or password.",
            Nothing
        )

    End Sub


    '=========================================================
    ' AUTHENTICATE NORMAL USER / ADMIN
    '=========================================================

    Private Function AuthenticateUser(
        ByVal email As String,
        ByVal password As String,
        ByVal conStr As String
    ) As Dictionary(Of String, Object)


        Using con As New SqlConnection(conStr)

            con.Open()


            Dim sql As String =
                "SELECT UserID, Email, Password, Role, Status " &
                "FROM dbo.Users " &
                "WHERE Email = @Email"


            Using cmd As New SqlCommand(sql, con)

                cmd.Parameters.Add(
                    "@Email",
                    SqlDbType.VarChar,
                    150
                ).Value = email


                Using reader As SqlDataReader =
                    cmd.ExecuteReader()


                    If Not reader.Read() Then

                        Return Nothing

                    End If


                    '=========================================
                    ' READ USER DATA
                    '=========================================

                    Dim userId As Integer =
                        Convert.ToInt32(
                            reader("UserID")
                        )


                    Dim dbEmail As String =
                        reader("Email").ToString().Trim()


                    Dim dbPassword As String =
                        reader("Password").ToString()


                    Dim role As String =
                        reader("Role").ToString().Trim()


                    '=========================================
                    ' PASSWORD CHECK
                    '=========================================

                    If dbPassword <> password Then

                        Return Nothing

                    End If


                    '=========================================
                    ' CLOSE READER BEFORE UPDATE
                    '=========================================

                    reader.Close()


                    '=========================================
                    ' UPDATE STATUS
                    '=========================================

                    Dim updateSql As String =
                        "UPDATE dbo.Users " &
                        "SET Status = 'Active' " &
                        "WHERE UserID = @UserID"


                    Using updateCmd As New SqlCommand(
                        updateSql,
                        con)

                        updateCmd.Parameters.Add(
                            "@UserID",
                            SqlDbType.Int
                        ).Value = userId

                        updateCmd.ExecuteNonQuery()

                    End Using


                    '=========================================
                    ' SESSION
                    '=========================================

                    Session("UserID") = userId
                    Session("Email") = dbEmail
                    Session("Role") = role
                    Session("Status") = "Active"


                    '=========================================
                    ' RESPONSE DATA
                    '=========================================

                    Dim userData As New Dictionary(
                        Of String, Object
                    )


                    userData.Add(
                        "userId",
                        userId
                    )

                    userData.Add(
                        "email",
                        dbEmail
                    )

                    userData.Add(
                        "role",
                        role
                    )

                    userData.Add(
                        "status",
                        "Active"
                    )

                    userData.Add(
                        "accountType",
                        "User"
                    )


                    Return userData

                End Using

            End Using

        End Using

    End Function


    '=========================================================
    ' AUTHENTICATE INVESTOR
    '=========================================================

    Private Function AuthenticateInvestor(
        ByVal email As String,
        ByVal password As String,
        ByVal conStr As String
    ) As Dictionary(Of String, Object)


        Using con As New SqlConnection(conStr)

            con.Open()


            Dim sql As String =
                "SELECT " &
                "InvestorID, " &
                "[Name], " &
                "[Email], " &
                "[PasswordHash] " &
                "FROM dbo.Investors " &
                "WHERE [Email] = @Email"


            Using cmd As New SqlCommand(sql, con)

                cmd.Parameters.Add(
                    "@Email",
                    SqlDbType.NVarChar,
                    150
                ).Value = email


                Using reader As SqlDataReader =
                    cmd.ExecuteReader()


                    If Not reader.Read() Then

                        Return Nothing

                    End If


                    '=========================================
                    ' READ INVESTOR DATA
                    '=========================================

                    Dim investorId As Integer =
                        Convert.ToInt32(
                            reader("InvestorID")
                        )


                    Dim investorName As String =
                        reader("Name").ToString().Trim()


                    Dim investorEmail As String =
                        reader("Email").ToString().Trim()


                    Dim storedHash As String = ""


                    If Not IsDBNull(
                        reader("PasswordHash")
                    ) Then

                        storedHash =
                            reader("PasswordHash").ToString().Trim()

                    End If


                    '=========================================
                    ' PASSWORD NOT CONFIGURED
                    '=========================================

                    If storedHash = "" Then

                        Return Nothing

                    End If


                    '=========================================
                    ' HASH PASSWORD
                    '=========================================

                    Dim enteredHash As String =
                        HashPassword(password)


                    '=========================================
                    ' PASSWORD CHECK
                    '=========================================

                    If Not storedHash.Equals(
                        enteredHash,
                        StringComparison.OrdinalIgnoreCase
                    ) Then

                        Return Nothing

                    End If


                    '=========================================
                    ' SESSION
                    '=========================================

                    Session("UserID") = investorId
                    Session("Email") = investorEmail
                    Session("Role") = "Investor"
                    Session("Status") = "Active"


                    '=========================================
                    ' RESPONSE DATA
                    '=========================================

                    Dim investorData As New Dictionary(
                        Of String, Object
                    )


                    investorData.Add(
                        "userId",
                        investorId
                    )

                    investorData.Add(
                        "name",
                        investorName
                    )

                    investorData.Add(
                        "email",
                        investorEmail
                    )

                    investorData.Add(
                        "role",
                        "Investor"
                    )

                    investorData.Add(
                        "status",
                        "Active"
                    )

                    investorData.Add(
                        "accountType",
                        "Investor"
                    )


                    Return investorData

                End Using

            End Using

        End Using

    End Function


    '=========================================================
    ' SHA-256 PASSWORD HASH
    '=========================================================

    Private Function HashPassword(
        ByVal password As String
    ) As String


        Using sha256 As SHA256 =
            sha256.Create()


            Dim bytes As Byte() =
                Encoding.UTF8.GetBytes(
                    password
                )


            Dim hashBytes As Byte() =
                sha256.ComputeHash(
                    bytes
                )


            Dim builder As New StringBuilder()


            For Each b As Byte In hashBytes

                builder.Append(
                    b.ToString("x2")
                )

            Next


            Return builder.ToString()

        End Using

    End Function


    '=========================================================
    ' GET VALUE FROM JSON
    '=========================================================

    Private Function GetJsonValue(
        ByVal data As Dictionary(Of String, Object),
        ByVal key As String
    ) As String


        If Not data.ContainsKey(key) Then

            Return ""

        End If


        If data(key) Is Nothing Then

            Return ""

        End If


        Return data(key).ToString().Trim()

    End Function


    '=========================================================
    ' WRITE JSON RESPONSE
    '=========================================================

    Private Sub WriteResponse(
        ByVal success As Boolean,
        ByVal message As String,
        ByVal data As Object
    )


        Dim jsonResponse As New Dictionary(
            Of String, Object
        )


        jsonResponse.Add(
            "success",
            success
        )


        jsonResponse.Add(
            "message",
            message
        )


        If data IsNot Nothing Then

            jsonResponse.Add(
                "data",
                data
            )

        End If


        Dim serializer As New JavaScriptSerializer()


        Response.Write(
            serializer.Serialize(
                jsonResponse
            )
        )

    End Sub

End Class

