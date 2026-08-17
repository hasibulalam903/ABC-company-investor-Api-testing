Imports System
Imports System.Configuration
Imports System.Data
Imports System.Data.SqlClient
Imports System.IO
Imports System.Text
Imports System.Web.Script.Serialization

Partial Class UserRegistration
    Inherits System.Web.UI.Page

    Protected Sub Page_Load(
        ByVal sender As Object,
        ByVal e As EventArgs
    ) Handles Me.Load

        Response.Clear()
        Response.ContentType = "application/json"
        Response.ContentEncoding = Encoding.UTF8

        Try

            ' ==========================================
            ' ONLY POST METHOD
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
            ' READ REQUEST BODY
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
            ' CONVERT JSON TO DICTIONARY
            ' ==========================================

            Dim serializer As New JavaScriptSerializer()

            Dim data As Dictionary(Of String, Object) =
                serializer.Deserialize(
                    Of Dictionary(Of String, Object)
                )(body)


            If data Is Nothing Then

                Response.StatusCode = 400

                WriteJson(New With {
                    .success = False,
                    .message = "Invalid JSON request."
                })

                Return

            End If


            ' ==========================================
            ' GET VALUES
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


            ' ==========================================
            ' VALIDATION
            ' ==========================================

            If name = "" Then

                BadRequest(
                    "Please enter your name."
                )

                Return

            End If


            If email = "" Then

                BadRequest(
                    "Please enter your email."
                )

                Return

            End If


            If mobile = "" Then

                BadRequest(
                    "Please enter your mobile number."
                )

                Return

            End If


            If password = "" Then

                BadRequest(
                    "Please enter your password."
                )

                Return

            End If


            If confirmPassword = "" Then

                BadRequest(
                    "Please confirm your password."
                )

                Return

            End If


            If password <> confirmPassword Then

                BadRequest(
                    "Passwords do not match."
                )

                Return

            End If


            ' ==========================================
            ' DATABASE CONNECTION
            ' ==========================================

            Dim conStr As String =
                ConfigurationManager.ConnectionStrings(
                    "InvestorDB"
                ).ConnectionString


            If String.IsNullOrWhiteSpace(conStr) Then

                Response.StatusCode = 500

                WriteJson(New With {
                    .success = False,
                    .message =
                        "InvestorDB connection string was not found."
                })

                Return

            End If


            Using con As New SqlConnection(conStr)

                con.Open()


                ' ==========================================
                ' CHECK DUPLICATE EMAIL
                ' ==========================================

                Dim checkSql As String =
                    "SELECT COUNT(*) " &
                    "FROM Users " &
                    "WHERE Email = @Email"


                Using checkCmd As New SqlCommand(
                    checkSql,
                    con
                )

                    checkCmd.Parameters.Add(
                        "@Email",
                        SqlDbType.VarChar,
                        150
                    ).Value = email


                    Dim existingUser As Integer =
                        Convert.ToInt32(
                            checkCmd.ExecuteScalar()
                        )


                    If existingUser > 0 Then

                        Response.StatusCode = 409

                        WriteJson(New With {
                            .success = False,
                            .message =
                                "An account with this email already exists."
                        })

                        Return

                    End If

                End Using


                ' ==========================================
                ' INSERT USER
                ' ==========================================

                Dim insertSql As String =
                    "INSERT INTO Users " &
                    "([Name], [Email], [Mobile], [Password], [Role], [Status]) " &
                    "VALUES " &
                    "(@Name, @Email, @Mobile, @Password, " &
                    "'User', 'Inactive')"


                Using cmd As New SqlCommand(
                    insertSql,
                    con
                )

                    cmd.Parameters.Add(
                        "@Name",
                        SqlDbType.VarChar,
                        150
                    ).Value = name


                    cmd.Parameters.Add(
                        "@Email",
                        SqlDbType.VarChar,
                        150
                    ).Value = email


                    cmd.Parameters.Add(
                        "@Mobile",
                        SqlDbType.VarChar,
                        15
                    ).Value = mobile


                    cmd.Parameters.Add(
                        "@Password",
                        SqlDbType.VarChar,
                        100
                    ).Value = password


                    Dim rowsAffected As Integer =
                        cmd.ExecuteNonQuery()


                    If rowsAffected <= 0 Then

                        Response.StatusCode = 500

                        WriteJson(New With {
                            .success = False,
                            .message =
                                "Account creation failed."
                        })

                        Return

                    End If

                End Using

            End Using


            ' ==========================================
            ' SUCCESS RESPONSE
            ' ==========================================

            Response.StatusCode = 201

            WriteJson(New With {
                .success = True,
                .message =
                    "Account created successfully. Please login.",
                .data = New With {
                    .name = name,
                    .email = email,
                    .mobile = mobile,
                    .role = "User",
                    .status = "Inactive"
                }
            })


        Catch ex As Exception

            Response.StatusCode = 500

            WriteJson(New With {
                .success = False,
                .message = "Registration error.",
                .error = ex.Message
            })

        Finally

            HttpContext.Current.ApplicationInstance.CompleteRequest()

        End Try

    End Sub


    ' ==========================================
    ' GET STRING FROM JSON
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
    ' WRITE JSON RESPONSE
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