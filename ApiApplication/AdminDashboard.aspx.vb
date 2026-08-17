Imports System
Imports System.Web.Script.Serialization

Partial Class AdminDashboard
    Inherits System.Web.UI.Page

    Protected Sub Page_Load(
        ByVal sender As Object,
        ByVal e As EventArgs
    ) Handles Me.Load

        Response.Clear()
        Response.ContentType = "application/json"
        Response.ContentEncoding = System.Text.Encoding.UTF8

        Try

            ' ==========================================
            ' ONLY GET METHOD
            ' ==========================================

            If Request.HttpMethod <> "GET" Then

                Response.StatusCode = 405

                WriteJson(New With {
                    .success = False,
                    .message = "Only GET method is allowed."
                })

                Return

            End If


            ' ==========================================
            ' CHECK LOGIN
            ' ==========================================

            If Session("UserID") Is Nothing Then

                Response.StatusCode = 401

                WriteJson(New With {
                    .success = False,
                    .message = "User is not logged in."
                })

                Return

            End If


            ' ==========================================
            ' CHECK ADMIN ROLE
            ' ==========================================

            If Session("Role") Is Nothing OrElse
               Not String.Equals(
                   Session("Role").ToString().Trim(),
                   "admin",
                   StringComparison.OrdinalIgnoreCase
               ) Then

                Response.StatusCode = 403

                WriteJson(New With {
                    .success = False,
                    .message = "Admin access required."
                })

                Return

            End If


            ' ==========================================
            ' ADMIN DASHBOARD RESPONSE
            ' ==========================================

            Dim responseData = New With {
                .success = True,
                .message = "Admin dashboard API working.",
                .userId = Session("UserID").ToString(),
                .role = Session("Role").ToString()
            }


            WriteJson(responseData)


        Catch ex As Exception

            Response.StatusCode = 500

            WriteJson(New With {
                .success = False,
                .message = ex.Message
            })

        Finally

            Response.End()

        End Try

    End Sub


    ' ==========================================
    ' WRITE JSON
    ' ==========================================

    Private Sub WriteJson(ByVal data As Object)

        Dim serializer As New JavaScriptSerializer()

        Response.Write(
            serializer.Serialize(data)
        )

    End Sub

End Class