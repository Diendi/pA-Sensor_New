/* USER CODE BEGIN Header */
/**
  ******************************************************************************
  * @file           : main.c
  * @brief          : Main program body
  ******************************************************************************
  * @attention
  *
  * pA-Receiver
  * Matthias Musil
  * 05.06.2024
  *
  ******************************************************************************
  */
/* USER CODE END Header */
/* Includes ------------------------------------------------------------------*/
#include "main.h"
#include "dma.h"
#include "usart.h"
#include "gpio.h"

/* Private includes ----------------------------------------------------------*/
/* USER CODE BEGIN Includes */
//#include "mm_usart.h" //not used anymore, but mm_usart provides same functionality as the HAL usart, but with the addition that it recognizes '$' as an end of message character
#include <stdlib.h>
#include <string.h>
#include <stdio.h>
//#include "usbd_cdc_if.h"
/* USER CODE END Includes */

/* Private typedef -----------------------------------------------------------*/
/* USER CODE BEGIN PTD */

/* USER CODE END PTD */

/* Private define ------------------------------------------------------------*/
/* USER CODE BEGIN PD */

//MCU specific
//define to simplify identification of data channels on usart
#define huart_V huart6
#define huart_I huart1
#define huart_UI huart6
#define huart_VCP huart3
#define USART_V USART6
#define USART_I USART1
#define USART_UI USART6
#define USART_VCP USART3

//DMA defines - needs to be adjusted according to the one used in the receiver board (varies when using different kinds of receiver MCUs)
//also have to use the according IRQ Handler
#define DMA DMA2
#define DMA_CHANNEL LL_DMA_STREAM_2



#define TRANSMISSION_BUFFERED 1		//defined: buffers incoming sensor data before transmitting
									//undefined: sends samples directly as they come in (using a 2 sample string long buffer)
#define RECEIVE_STRING 1			//defined: data comes in on one UART as string
									//undefined: data comes in as bytes on 2 UARTs - can only work if data UARTs run at min 5 MBaud


#if defined(TRANSMISSION_BUFFERED)
	#define DMABUFFLENGTH 45000 //1 x 9 x 5000, stores 5000 sample pairs, corresponds to 400ms of data in the buffer at 12.5kSps
#else
	#define DMABUFFLENGTH 18 //is twice the length of a single sample string, data is sent whenever a single string is fully received
#endif



#define RXBUFFERSIZE 12 //for USART RX UI, config strings sent from PC user interface must have this length

/* USER CODE END PD */

/* Private macro -------------------------------------------------------------*/
/* USER CODE BEGIN PM */
/**
 * \brief           Calculate length of statically allocated array
 */
#define ARRAY_LEN(x)            (sizeof(x) / sizeof((x)[0])) //returns size of the buffer

/* USER CODE END PM */

/* Private variables ---------------------------------------------------------*/

/* USER CODE BEGIN PV */
//could be that some of these variables are unused

//UART variables
__IO ITStatus MsgReady = RESET;		//Uart Rx message ready flag - notifies that a command was received from UI

char vcp_rx_buffer[RXBUFFERSIZE];	//Uart Rx buffer for messages from UI through VCP
char echo[RXBUFFERSIZE];	//for uart echo, stores command strings from UI

//UART DMA BUFF
uint8_t uart_dma_buffer[DMABUFFLENGTH];
//send buffer for transmission of data previously received to UI through VCP
uint8_t sendbuff[DMABUFFLENGTH];

//byte buffers when receiving bytes on both UARTs
uint16_t sensor_V;
uint16_t sensor_I;
char sendstr[9];	//variable that holds the sample pair string to be sent
/* USER CODE END PV */

/* Private function prototypes -----------------------------------------------*/
void SystemClock_Config(void);
/* USER CODE BEGIN PFP */

//VCP functions
void vcp_tx(char msg[]);
int vcp_rx(char msg[]);
void vcp_rx_Init(void);
//debugging
void debug_toggle(void);
//UART DMA and buffer functions
void uart_dma_check(void);
void usart_process_data(const void* data, size_t len);
//for sending bytes as string
void vcp_tx_sample_char(void);




/* USER CODE END PFP */

/* Private user code ---------------------------------------------------------*/
/* USER CODE BEGIN 0 */

/* USER CODE END 0 */

/**
  * @brief  The application entry point.
  * @retval int
  */
int main(void)
{

  /* USER CODE BEGIN 1 */

  /* USER CODE END 1 */

  /* MCU Configuration--------------------------------------------------------*/

  /* Reset of all peripherals, Initializes the Flash interface and the Systick. */
  HAL_Init();

  /* USER CODE BEGIN Init */

  /* USER CODE END Init */

  /* Configure the system clock */
  SystemClock_Config();

  /* USER CODE BEGIN SysInit */

  /* USER CODE END SysInit */

  /* Initialize all configured peripherals */
  MX_GPIO_Init();
  MX_DMA_Init();
  MX_USART1_UART_Init();
  MX_USART3_UART_Init();
  MX_USART6_UART_Init();
  /* USER CODE BEGIN 2 */

  /* USER CODE END 2 */

  /* Infinite loop */
  /* USER CODE BEGIN WHILE */

  //debug_toggle();  //use this to measure timings and as trigger input for scope to see startup

#if defined(RECEIVE_STRING) //receiving data as string on single UART to DMA buffer
  //start receiving samples on uart_I
  HAL_UART_Receive_DMA(&huart_I, (uint8_t *)&uart_dma_buffer, DMABUFFLENGTH); //start receive to circular DMA buffer
#else //receiving data on both UARTs as bytes
  HAL_UART_Receive_DMA(&huart_I, (uint8_t *)&sensor_I, 2); //start receive to circular DMA buffer
  HAL_UART_Receive_DMA(&huart_V, (uint8_t *)&sensor_V, 2); //start receive to circular DMA buffer
#endif
  //start receive on VCP line uart_UI
  vcp_rx_Init();

  while (1)
  {

	  //echo function for debugging
	  /* if(vcp_rx(echo)==1)
	 	 {
		  vcp_tx(echo);
	 	 }*/

	  //poll for received message and then send received config string to sensor
	  if(MsgReady==SET)
	  	{
	  	  //Reset ready flags
	  	  MsgReady = RESET;

		  HAL_UART_Transmit_DMA(&huart_UI, (uint8_t*)vcp_rx_buffer, 12); //hand over to TX
	  }



    /* USER CODE END WHILE */

    /* USER CODE BEGIN 3 */
  }
  /* USER CODE END 3 */
}

/**
  * @brief System Clock Configuration
  * @retval None
  */
void SystemClock_Config(void)
{
  RCC_OscInitTypeDef RCC_OscInitStruct = {0};
  RCC_ClkInitTypeDef RCC_ClkInitStruct = {0};

  /** Initializes the RCC Oscillators according to the specified parameters
  * in the RCC_OscInitTypeDef structure.
  */
  RCC_OscInitStruct.OscillatorType = RCC_OSCILLATORTYPE_HSE;
  RCC_OscInitStruct.HSEState = RCC_HSE_BYPASS;
  RCC_OscInitStruct.PLL.PLLState = RCC_PLL_ON;
  RCC_OscInitStruct.PLL.PLLSource = RCC_PLLSOURCE_HSE;
  RCC_OscInitStruct.PLL.PLLM = 8;
  RCC_OscInitStruct.PLL.PLLN = 240;
  RCC_OscInitStruct.PLL.PLLP = RCC_PLLP_DIV2;
  RCC_OscInitStruct.PLL.PLLQ = 5;
  if (HAL_RCC_OscConfig(&RCC_OscInitStruct) != HAL_OK)
  {
    Error_Handler();
  }

  /** Initializes the CPU, AHB and APB buses clocks
  */
  RCC_ClkInitStruct.ClockType = RCC_CLOCKTYPE_HCLK|RCC_CLOCKTYPE_SYSCLK
                              |RCC_CLOCKTYPE_PCLK1|RCC_CLOCKTYPE_PCLK2;
  RCC_ClkInitStruct.SYSCLKSource = RCC_SYSCLKSOURCE_PLLCLK;
  RCC_ClkInitStruct.AHBCLKDivider = RCC_SYSCLK_DIV1;
  RCC_ClkInitStruct.APB1CLKDivider = RCC_HCLK_DIV4;
  RCC_ClkInitStruct.APB2CLKDivider = RCC_HCLK_DIV2;

  if (HAL_RCC_ClockConfig(&RCC_ClkInitStruct, FLASH_LATENCY_3) != HAL_OK)
  {
    Error_Handler();
  }
}

/* USER CODE BEGIN 4 */
/* #######################################################################################
 * #								Interrupt Callbacks									 #
 * #######################################################################################
 */

/**
  * @brief EXTI line detection callbacks
  * @param GPIO_Pin: Specifies the pins connected EXTI line
  * @retval None
  */
void HAL_GPIO_EXTI_Callback(uint16_t GPIO_Pin)
{
	//placeholder
}

/**
  * @brief Rx Transfer completed callback.
  * @param huart UART handle.
  * @retval None
  */
void HAL_UART_RxCpltCallback(UART_HandleTypeDef *UartHandle)
{



  //handle receive of samples from sensor
  if (UartHandle->Instance==USART_I) //current sample arrives first
  {
	 // HAL_GPIO_TogglePin(LD1_GPIO_Port,LD1_Pin);

  }
  else if(UartHandle->Instance==USART_V) //voltage sample arrives second
  {
#if defined(RECEIVE_STRING)
	  //do nothing
#else
	  vcp_tx_sample_char(); //transmit previously received byte sample pair as string
#endif
  }
  else if(UartHandle->Instance==USART_VCP) //config message received from PC
  {
	  MsgReady = SET;
  }

}
/**
  * @brief  Tx Transfer completed callback
  * @param  UartHandle: UART handle.
  * @note
  * @retval None
  */
void HAL_UART_TxCpltCallback(UART_HandleTypeDef *UartHandle)
{
	//placeholder
}

/**
  * @brief  UART Error Callback
  * @param  UartHandle: UART handle.
  * @note resets USART in case of an error   !! This fixed the USART error that is caused, when too many commands are received within a short time
  * @retval None
  */
void HAL_UART_ErrorCallback(UART_HandleTypeDef *huart)
{
	//placeholder
}

/* #######################################################################################
 * #								Private functions									 #
 * #######################################################################################
 */


/** @brief toggle the debug pin, e.g. for triggering on scope, timings etc
  * @param message: message to transmit
  * @retval None
  */
void debug_toggle()
{
	HAL_GPIO_TogglePin(DO_Debug_GPIO_Port,DO_Debug_Pin);
}

/**
  * @brief simplified USART transmit function
  * @param message: message to transmit
  * @retval None
  */
void vcp_tx(char msg[])
{
	if(HAL_UART_Transmit_IT(&huart_VCP, (uint8_t*)msg, strlen(msg)) != HAL_OK)
	{
		Error_Handler();
	}
}

/**
  * @brief simplified USART receive function, polls whether a message is ready and returns message in *msg
  * @note UNUSED
  * @param
  * @retval
  */
int vcp_rx(char *msg)
{
	if(MsgReady==SET)
	{

	  //Reset ready flags
	  MsgReady = RESET;
	  //uart_Rx_active=0;

	  //copy received message to return pointer msg
	  char *ptr=vcp_rx_buffer;
	  while(*(msg++) = *(ptr++));

	  //Reset buffer
	  //memset(&vcp_rx_buffer[0],0,RXBUFFERSIZE);

	  return 1;
	}
	return 0;
}

/**
  * @brief Initial call of HAL_UART_Receive_DMA to enable Rx
  * @param
  * @retval
  */
void vcp_rx_Init(void)
{

	//receives data via UART and stores via DMA to vcp_rx_buffer until RXBUFFERSIZE bytes are received
  if(HAL_UART_Receive_DMA(&huart_VCP, (uint8_t *)vcp_rx_buffer, RXBUFFERSIZE) != HAL_OK)
  {
		  Error_Handler();
  }
}

/**
  * @brief send a single sample pair as string through VCP
  * @note is only used when samples are sent from sensor to receiver individually (i.e. not buffered) and as bytes
  * @param
  * @retval None
  */
void vcp_tx_sample_char(void)
{
	//format byte data into chars and terminate with '$' to make sure the data is correctly interpreted at the PC C# UI
	//sending data directly as bytes with some form or number of 'sync bytes' can work OK, but always danger of data loss/corruption
	//because no unique byte exists which cannot happen in the data stream
	sprintf(sendstr, "%4d%4d$",sensor_I,sensor_V);
	HAL_UART_Transmit_IT(&huart_VCP, (uint8_t*)sendstr, 9);
}

/**
  * @brief checks the new position in the uart dma receive buffer "uart_dma_buffer" and initiates further processing
  * @note Reference: https://github.com/MaJerle/stm32-usart-uart-dma-rx-tx
  * @param
  * @retval None
  */
void uart_dma_check(void) {
    static size_t old_pos;
    size_t pos;

    /* Calculate current position in buffer and check for new data available */
    pos = ARRAY_LEN(uart_dma_buffer) - LL_DMA_GetDataLength(DMA, DMA_CHANNEL); //second function returns remaining number of bytes to be transmitted to buffer from DMA
    if (pos != old_pos) {                       /* Check change in received data */
        if (pos > old_pos) {                    /* Current position is over previous one */
            /*
             * Processing is done in "linear" mode.
             *
             * Application processing is fast with single data block,
             * length is simply calculated by subtracting pointers
             *
             * [   0   ]
             * [   1   ] <- old_pos |------------------------------------|
             * [   2   ]            |                                    |
             * [   3   ]            | Single block (len = pos - old_pos) |
             * [   4   ]            |                                    |
             * [   5   ]            |------------------------------------|
             * [   6   ] <- pos //pos points to next empty index in buffer
             * [   7   ]
             * [ N - 1 ]
             */
            usart_process_data(&uart_dma_buffer[old_pos], pos - old_pos);
        } else {
            /*
             * Processing is done in "overflow" mode..
             *
             * Application must process data twice,
             * since there are 2 linear memory blocks to handle
             *
             * [   0   ]            |---------------------------------|
             * [   1   ]            | Second block (len = pos)        |
             * [   2   ]            |---------------------------------|
             * [   3   ] <- pos
             * [   4   ] <- old_pos |---------------------------------|
             * [   5   ]            |                                 |
             * [   6   ]            | First block (len = N - old_pos) |
             * [   7   ]            |                                 |
             * [ N - 1 ]            |---------------------------------|
             */
            usart_process_data(&uart_dma_buffer[old_pos], ARRAY_LEN(uart_dma_buffer) - old_pos);
            if (pos > 0) { //if buffer was exactly full, pos will point to 0, i.e. there's no more data available, in this case nothing else to do. only if data wrapped around circular buffer
                usart_process_data(&uart_dma_buffer[0], pos);
            }
        }
        old_pos = pos;                          /* Save current position as old for next transfers */
    }
}

/**
 * \brief           Store data to send buffer and initiate UART DMA transmit
 * \note
 * \param[in]       data: Data to process
 * \param[in]       len: Length in units of bytes
 */
void usart_process_data(const void* data, size_t len) {
    const uint8_t* d = data;
    uint8_t* buff = &sendbuff[0];
    /*
     * This function is called on DMA TC or HT events,
     *
     * takes new samples from buffer, formats them into a string and sends to the receiver
     */


    //process/copy data
    for (size_t i = len; i > 0; --i, ++d,buff++) {
    	*buff = *d;
    }

    // Check for sync character '$' and assert length between them
    size_t last_sync_pos = (size_t)(-1);
    for (size_t i = 0; i < len; ++i) {
        if (((uint8_t*)data)[i] == '$') {
            if (last_sync_pos != (size_t)(-1)) {
                size_t diff = i - last_sync_pos - 1;
                if (diff == 4) {
                    __BKPT(0); // Breakpoint when length between '$' is 4
                }
            }
            last_sync_pos = i;
        }
    }

    HAL_UART_Transmit_DMA(&huart_VCP, (uint8_t*)sendbuff, len);

}

/**
  * @brief This function handles DMA1 channel1 global interrupt.
  * @note needed for the buffered receive/send approach done with uart_dma_check and usart_process_data
  * @important need to configure STMCube Project s.t. this handler is not generated in code generation
  */
void DMA2_Stream2_IRQHandler(void)
{

	HAL_GPIO_TogglePin(LED_RECEIVING_GPIO_Port,LED_RECEIVING_Pin);

	 /* Check half-transfer complete interrupt */
		if (LL_DMA_IsEnabledIT_HT(DMA, DMA_CHANNEL) && LL_DMA_IsActiveFlag_HT2(DMA)) {
			LL_DMA_ClearFlag_HT2(DMA);             /* Clear half-transfer complete flag */
			uart_dma_check();                       /* Check for data to process */
		}

		/* Check transfer-complete interrupt */
		if (LL_DMA_IsEnabledIT_TC(DMA, DMA_CHANNEL) && LL_DMA_IsActiveFlag_TC2(DMA)) {
			LL_DMA_ClearFlag_TC2(DMA);             /* Clear transfer complete flag */
			uart_dma_check();                       /* Check for data to process */
		}
}

/* USER CODE END 4 */

/**
  * @brief  This function is executed in case of error occurrence.
  * @retval None
  */
void Error_Handler(void)
{
  /* USER CODE BEGIN Error_Handler_Debug */
  /* User can add his own implementation to report the HAL error return state */
  //__disable_irq();
  while (1)
  {		  //blinks the red LED in case of error, could include code to resolve error state here
	  	  HAL_Delay(500);
		  HAL_GPIO_TogglePin(LED_ERROR_GPIO_Port,LED_ERROR_Pin);
  }
  /* USER CODE END Error_Handler_Debug */
}

#ifdef  USE_FULL_ASSERT
/**
  * @brief  Reports the name of the source file and the source line number
  *         where the assert_param error has occurred.
  * @param  file: pointer to the source file name
  * @param  line: assert_param error line source number
  * @retval None
  */
void assert_failed(uint8_t *file, uint32_t line)
{
  /* USER CODE BEGIN 6 */
  /* User can add his own implementation to report the file name and line number,
     ex: printf("Wrong parameters value: file %s on line %d\r\n", file, line) */
  /* USER CODE END 6 */
}
#endif /* USE_FULL_ASSERT */
