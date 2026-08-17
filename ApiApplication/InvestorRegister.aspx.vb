Imports System
Imports System.Configuration
Imports System.Data
Imports System.Data.SqlClient
Imports System.IO
Imports System.Security.Cryptography
Imports System.Text
Imports System.Web.Script.Serialization

Partial Class InvestorRegister
    Inherits System.Web.UI.Page

    Private ReadOnly conStr As String =
        ConfigurationManager.ConnectionStrings(
            "InvestorDB"
        ).ConnectionString


    Protected Sub Page_Load(
        ByVal sender As Object,
        ByVal e As EventArgs
    ) Handles Me.Load

        Response.Clear()
        Response.ContentType = "application/json"
        Response.ContentEncoding = Encoding.UTF8

        Try

            ' ==========================================
            ' ONLY POST
            ' ==========================================

            If Request.HttpMethod <> "POST" Then

                Response.StatusCode = 405

                WriteJson(New With {
                    .success = False,
                    .message = "Only POST method is allowed."
                })

                Return

            End If


            ' ==========================================
            ' READ JSON
            ' ==========================================

            Dim body As String

            Using reader As New StreamReader(
                Request.InputStream
            )

                body = reader.ReadToEnd()

            End Using


            If String.IsNullOrWhiteSpace(body) Then

                Response.StatusCode = 400

                WriteJson(New With {
                    .success = False,
                    .message = "Request body is required."
                })

                Return

            End If


            ' ==========================================
            ' DESERIALIZE
            ' ==========================================

            Dim serializer As New JavaScriptSerializer()

            Dim data As Dictionary(Of String, Object) =
                serializer.Deserialize(
                    Of Dictionary(Of String, Object)
                )(body)


            ' ==========================================
            ' GET FORM DATA
            ' ==========================================

            Dim name As String =
                GetString(data, "name")

            Dim email As String =
                GetString(data, "email")

            Dim mobile As String =
                GetString(data, "mobile")

            Dim password As String =
                GetString(data, "password")

            Dim confirmPassword As String =
                GetString(data, "confirmPassword")

            Dim department As String =
                GetString(data, "department")

            Dim designation As String =
                GetString(data, "designation")

            Dim investmentText As String =
                GetString(data, "investmentAmount")


            ' ==========================================
            ' VALIDATION
            ' ==========================================

            If name = "" Then
                BadRequest("Please enter your name.")
                Return
            End If

            If email = "" Then
                BadRequest("Please enter your email.")
                Return
            End If

            If mobile = "" Then
                BadRequest("Please enter your mobile number.")
                Return
            End If

            If password = "" Then
                BadRequest("Please enter a password.")
                Return
            End If

            If password.Length < 6 Then
                BadRequest("Password must be at least 6 characters.")
                Return
            End If

            If password <> confirmPassword Then
                BadRequest(
                    "Password and confirm password do not match."
                )
                Return
            End If

            If department = "" Then
                BadRequest("Please select a department.")
                Return
            End If

            If designation = "" Then
                BadRequest("Please select a designation.")
                Return
            End If

            If investmentText = "" Then
                BadRequest("Please enter investment amount.")
                Return
            End If


            ' ==========================================
            ' INVESTMENT AMOUNT
            ' ==========================================

            Dim investmentAmount As Decimal

            If Not Decimal.TryParse(
                investmentText,
                investmentAmount
            ) Then

                BadRequest(
                    "Please enter a valid investment amount."
                )

                Return

            End If


            If investmentAmount < 0 Then

                BadRequest(
                    "Investment amount cannot be negative."
                )

                Return

            End If


            ' ==========================================
            ' DATABASE
            ' ==========================================

            Using con As New SqlConnection(conStr)

                con.Open()


                ' ==========================================
                ' DUPLICATE EMAIL
                ' ==========================================

                Dim emailSql As String =
                    "SELECT COUNT(*) " &
                    "FROM dbo.Investors " &
                    "WHERE [Email] = @Email"


                Using cmd As New SqlCommand(
                    emailSql,
                    con
                )

                    cmd.Parameters.Add(
                        "@Email",
                        SqlDbType.NVarChar,
                        150
                    ).Value = email


                    Dim count As Integer =
                        Convert.ToInt32(
                            cmd.ExecuteScalar()
                        )


                    If count > 0 Then

                        BadRequest(
                            "This email is already registered."
                        )

                        Return

                    End If

                End Using


                ' ==========================================
                ' DUPLICATE MOBILE
                ' ==========================================

                Dim mobileSql As String =
                    "SELECT COUNT(*) " &
                    "FROM dbo.Investors " &
                    "WHERE [Mobile] = @Mobile"


                Using cmd As New SqlCommand(
                    mobileSql,
                    con
                )

                    cmd.Parameters.Add(
                        "@Mobile",
                        SqlDbType.NVarChar,
                        20
                    ).Value = mobile


                    Dim count As Integer =
                        Convert.ToInt32(
                            cmd.ExecuteScalar()
                        )


                    If count > 0 Then

                        BadRequest(
                            "This mobile number is already registered."
                        )

                        Return

                    End If

                End Using


                ' ==========================================
                ' HASH PASSWORD
                ' ==========================================

                Dim passwordHash As String =
                    HashPassword(password)


                ' ==========================================
                ' INSERT
                ' ==========================================

                Dim insertSql As String =
                    "INSERT INTO dbo.Investors " &
                    "([Name], [Email], [Mobile], " &
                    "[Department], [Designation], " &
                    "[InvestmentAmount], [PasswordHash]) " &
                    "VALUES " &
                    "(@Name, @Email, @Mobile, " &
                    "@Department, @Designation, " &
                    "@InvestmentAmount, @PasswordHash)"


                Using cmd As New SqlCommand(
                    insertSql,
                    con
                )

                    cmd.Parameters.Add(
                        "@Name",
                        SqlDbType.NVarChar,
                        100
                    ).Value = name


                    cmd.Parameters.Add(
                        "@Email",
                        SqlDbType.NVarChar,
                        150
                    ).Value = email


                    cmd.Parameters.Add(
                        "@Mobile",
                        SqlDbType.NVarChar,
                        20
                    ).Value = mobile


                    cmd.Parameters.Add(
                        "@Department",
                        SqlDbType.NVarChar,
                        100
                    ).Value = department


                    cmd.Parameters.Add(
                        "@Designation",
                        SqlDbType.NVarChar,
                        100
                    ).Value = designation


                    Dim pInvestment =
                        cmd.Parameters.Add(
                            "@InvestmentAmount",
                            SqlDbType.Decimal
                        )

                    pInvestment.Precision = 18
                    pInvestment.Scale = 2
                    pInvestment.Value = investmentAmount


                    cmd.Parameters.Add(
                        "@PasswordHash",
                        SqlDbType.NVarChar,
                        255
                    ).Value = passwordHash


                    cmd.ExecuteNonQuery()

                End Using

            End Using


            ' ==========================================
            ' SUCCESS RESPONSE
            ' ==========================================

            Response.StatusCode = 201

            WriteJson(New With {
                .success = True,
                .message = "Investor registered successfully.",
                .data = New With {
                    .name = name,
                    .email = email,
                    .mobile = mobile,
                    .department = department,
                    .designation = designation,
                    .investmentAmount = investmentAmount
                }
            })


        Catch ex As Exception

            Response.StatusCode = 500

            WriteJson(New With {
                .success = False,
                .message = "Registration failed.",
                .error = ex.Message
            })

        Finally

            HttpContext.Current.ApplicationInstance.CompleteRequest()

        End Try

    End Sub


    ' ==========================================
    ' GET JSON VALUE
    ' ==========================================

    Private Function GetString(
        ByVal data As Dictionary(Of String, Object),
        ByVal key As String
    ) As String

        If data Is Nothing Then
            Return ""
        End If

        If Not data.ContainsKey(key) Then
            Return ""
        End If

        If data(key) Is Nothing Then
            Return ""
        End If

        Return data(key).ToString().Trim()

    End Function


    ' ==========================================
    ' HASH PASSWORD
    ' ==========================================

    Private Function HashPassword(
        ByVal password As String
    ) As String

        Using sha256 As SHA256 =
            SHA256.Create()

            Dim bytes As Byte() =
                Encoding.UTF8.GetBytes(password)

            Dim hashBytes As Byte() =
                sha256.ComputeHash(bytes)

            Dim builder As New StringBuilder()

            For Each b As Byte In hashBytes

                builder.Append(
                    b.ToString("x2")
                )

            Next

            Return builder.ToString()

        End Using

    End Function


    ' ==========================================
    ' BAD REQUEST
    ' ==========================================

    Private Sub BadRequest(
        ByVal message As String
    )

        Response.StatusCode = 400

        WriteJson(New With {
            .success = False,
            .message = message
        })

    End Sub


    ' ==========================================
    ' JSON RESPONSE
    ' ==========================================

    Private Sub WriteJson(
        ByVal data As Object
    )

        Dim serializer As New JavaScriptSerializer()

        Response.Write(
            serializer.Serialize(data)
        )

    End Sub

End Class