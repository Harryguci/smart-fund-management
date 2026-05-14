# Azure VM Setup for SFMS Test Deployments

This guide creates a single Azure Linux VM sized for SFMS test deployments.

Recommended size:

- `Standard_D4s_v5`
- 4 vCPUs
- 16 GiB RAM

References:

- [Create a Linux VM in the Azure portal](https://learn.microsoft.com/en-us/azure/virtual-machines/linux/quick-create-portal)
- [Dsv5 size series](https://learn.microsoft.com/en-us/azure/virtual-machines/sizes/general-purpose/dsv5-series)

## Step-by-step

1. Sign in to the [Azure portal](https://portal.azure.com).
2. Search for `Virtual machines`.
3. Open **Virtual machines**.
4. Select **Create** -> **Virtual machine**.
5. In **Basics**, choose your **Subscription** and either create a new **Resource group** or pick an existing one.
6. Set these values:
   - **Virtual machine name**: `sfms-test-vm`
   - **Region**: choose the region you want to deploy in
   - **Availability options**: `No infrastructure redundancy required`
   - **Security type**: `Standard`
   - **Image**: `Ubuntu Server 22.04 LTS - Gen2`
7. In **Size**, click **See all sizes** and select `Standard_D4s_v5`.
8. Under **Administrator account**:
   - **Authentication type**: `SSH public key`
   - **Username**: `azureuser`
   - **SSH public key source**: `Generate new key pair`
   - **Key pair name**: `sfms-key`
9. Under **Inbound port rules**:
   - Select **Allow selected ports**
   - Check `SSH (22)`
   - If you plan to test a web app directly, also open `HTTP (80)` and optionally `HTTPS (443)`
10. Select **Review + create**.
11. Wait for validation to pass, then select **Create**.
12. When prompted, download the private key `.pem` file.
13. After deployment finishes, open the VM resource and copy its **Public IP address**.
14. SSH into the VM from your machine:

```bash
ssh -i /path/to/sfms-key.pem azureuser@<public-ip>
```

## Recommended defaults

- Use **Ubuntu 22.04 LTS**
- Use **`Standard_D4s_v5`**
- Open only `22`, `80`, and `443` for a test site
- Keep the database private unless remote access is required

## Notes

- If `Standard_D4s_v5` does not appear, try a different Azure region.
- If Azure blocks the size selection, check your subscription vCPU quota.
- Azure VM size availability depends on region and subscription.
